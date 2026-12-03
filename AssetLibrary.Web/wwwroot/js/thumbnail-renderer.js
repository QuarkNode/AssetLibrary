import * as THREE from 'three';

import { OBJLoader } from 'three/addons/loaders/OBJLoader.js';
import { STLLoader } from 'three/addons/loaders/STLLoader.js';
import { FBXLoader } from 'three/addons/loaders/FBXLoader.js';

// ---------------------------------------------------------------------------
// Configuration
// ---------------------------------------------------------------------------

const MATCAP_URL = '/images/matcaps/basic_bright.png';

// true  = use the PNG matcap, and fall back to the built-in gradient if the
//         file cannot be loaded (404, wrong MIME type, network error...).
// false = always use the built-in gradient (the original, file-free look).
const USE_PNG_MATCAP = true;

const MIN_SIZE = 64;
const MAX_SIZE = 2048;

// Formats the renderer can parse. Keep in sync with the server-side allow-list
// in AssetController.GetModelPreview and TrashController.GetModelPreview
// (".obj", ".stl", ".fbx").
const SUPPORTED_EXTENSIONS = ['obj', 'stl', 'fbx'];

// 1.12 = approximately 5% margin on each side along the limiting dimension.
const PADDING = 1.12;

// Isometric-style viewing direction.
const VIEW_DIRECTION = new THREE.Vector3(1, 0.7, 1).normalize();

// A matcap is a pre-lit image, so tone mapping (e.g. ACES) tends to dim and
// desaturate it. NoToneMapping shows the matcap the way it was authored.
// If the highlights in your PNG look clipped, try THREE.ACESFilmicToneMapping.
const TONE_MAPPING = THREE.NoToneMapping;

// ---------------------------------------------------------------------------
// Shared resources (created once, reused by every thumbnail)
// ---------------------------------------------------------------------------

let matcapPromise = null;
let sharedRenderer = null;

/**
 * Built-in gradient Matcap. It is drawn on a canvas, so it needs no network
 * request and cannot fail. This is what the original, working code used.
 *
 * @returns {THREE.CanvasTexture}
 */
function createGradientMatcap() {

    const canvas = document.createElement('canvas');
    canvas.width = 256;
    canvas.height = 256;

    const context = canvas.getContext('2d');

    if (!context) {
        throw new Error('Could not create Matcap texture.');
    }

    const gradient = context.createRadialGradient(
        85, 75, 10,
        128, 128, 150
    );

    gradient.addColorStop(0, '#ffffff');
    gradient.addColorStop(0.25, '#dce5ed');
    gradient.addColorStop(0.55, '#8da9b8');
    gradient.addColorStop(0.8, '#526b7a');
    gradient.addColorStop(1, '#263945');

    context.fillStyle = gradient;
    context.fillRect(0, 0, 256, 256);

    const texture = new THREE.CanvasTexture(canvas);
    texture.colorSpace = THREE.SRGBColorSpace;

    return texture;
}

/**
 * Loads the PNG Matcap. If that fails for any reason, falls back to the
 * built-in gradient so a thumbnail is always produced.
 * Standard PNGs are sRGB-encoded, so colorSpace is set to THREE.SRGBColorSpace.
 *
 * @returns {Promise<THREE.Texture>}
 */
async function loadMatcapTexture() {

    if (USE_PNG_MATCAP) {

        try {
            const texture = await new THREE.TextureLoader().loadAsync(MATCAP_URL);
            texture.colorSpace = THREE.SRGBColorSpace;
            return texture;
        } catch (error) {
            console.warn(
                `Could not load the PNG Matcap (${MATCAP_URL}). ` +
                'Using the built-in gradient instead.',
                error
            );
        }
    }

    return createGradientMatcap();
}

/**
 * Returns the Matcap texture, created once and shared by all thumbnails.
 *
 * @returns {Promise<THREE.Texture>}
 */
function getMatcapTexture() {

    if (!matcapPromise) {
        matcapPromise = loadMatcapTexture();
    }

    return matcapPromise;
}

/**
 * Returns a single WebGL renderer shared by all thumbnails.
 * Creating a renderer per thumbnail leaks WebGL contexts (browsers allow
 * only ~16) and leaves listeners on the shared Matcap texture.
 *
 * @returns {THREE.WebGLRenderer}
 */
function getRenderer() {

    if (!sharedRenderer) {

        const renderer = new THREE.WebGLRenderer({
            antialias: true,
            alpha: true,
            preserveDrawingBuffer: true
        });

        // Transparent background.
        renderer.setClearColor(0x000000, 0);
        renderer.setPixelRatio(1);

        renderer.outputColorSpace = THREE.SRGBColorSpace;
        renderer.toneMapping = TONE_MAPPING;

        // If the GPU context is lost, create a fresh renderer next time.
        renderer.domElement.addEventListener('webglcontextlost', () => {
            if (sharedRenderer === renderer) {
                sharedRenderer = null;
            }
            renderer.dispose();
        });

        sharedRenderer = renderer;
    }

    return sharedRenderer;
}

// ---------------------------------------------------------------------------
// Helpers
// ---------------------------------------------------------------------------

function validateSize(size) {

    if (!Number.isInteger(size) || size < MIN_SIZE || size > MAX_SIZE) {
        throw new Error(
            `Thumbnail size must be between ${MIN_SIZE} and ${MAX_SIZE} pixels.`
        );
    }
}

function getExtension(file) {

    return file.name
        .split('.')
        .pop()
        .toLowerCase();
}

/**
 * Parses an uploaded file into a Three.js object.
 *
 * @param {File} file
 * @returns {Promise<THREE.Object3D>}
 */
async function loadModel(file) {

    const extension = getExtension(file);

    const buffer = await file.arrayBuffer();

    let model = null;

    switch (extension) {

        case 'obj': {
            const text = new TextDecoder().decode(buffer);
            model = new OBJLoader().parse(text);
            break;
        }

        case 'stl': {
            const geometry = new STLLoader().parse(buffer);
            geometry.computeVertexNormals();

            // Placeholder only. It is replaced by a Matcap material before
            // rendering.
            model = new THREE.Mesh(geometry, new THREE.MeshBasicMaterial());
            break;
        }

        case 'fbx': {
            model = new FBXLoader().parse(buffer, '');
            break;
        }

        default:
            throw new Error(`Unsupported 3D model format: .${extension}`);
    }

    if (!model) {
        throw new Error(`Could not load model: ${file.name}`);
    }

    return model;
}

/**
 * Replaces every mesh material in the model with a Matcap material.
 * The replaced materials are collected so they can be disposed later.
 *
 * @param {THREE.Object3D} model
 * @param {THREE.Texture} matcap
 * @param {Set<THREE.Material>} originalMaterials
 */
function applyMatcap(model, matcap, originalMaterials) {

    model.traverse(object => {

        if (!object.isMesh) {
            return;
        }

        // A Matcap material shades from normals. Without them the mesh
        // renders black or garbled (e.g. OBJ files that omit normals).
        if (object.geometry && !object.geometry.attributes.normal) {
            object.geometry.computeVertexNormals();
        }

        const oldMaterials = Array.isArray(object.material)
            ? object.material
            : [object.material];

        oldMaterials.forEach(material => {
            if (material) {
                originalMaterials.add(material);
            }
        });

        // The original colour is intentionally NOT copied. A colour here
        // would multiply (tint) the Matcap and dull its lighting.
        const newMaterials = oldMaterials.map(material => {
            return new THREE.MeshMatcapMaterial({
                matcap,
                side: material?.side ?? THREE.FrontSide
            });
        });

        object.material = Array.isArray(object.material)
            ? newMaterials
            : newMaterials[0];
    });
}

/**
 * Disposes geometries and materials. The shared Matcap texture and the
 * shared renderer are deliberately NOT disposed.
 *
 * @param {THREE.Object3D[]} models
 * @param {Set<THREE.Material>} originalMaterials
 */
function disposeModels(models, originalMaterials) {

    const geometries = new Set();
    const materials = new Set();

    for (const model of models) {

        model.traverse(object => {

            if (!object.isMesh) {
                return;
            }

            if (object.geometry) {
                geometries.add(object.geometry);
            }

            const objectMaterials = Array.isArray(object.material)
                ? object.material
                : [object.material];

            objectMaterials.forEach(material => {
                if (material) {
                    materials.add(material);
                }
            });
        });
    }

    geometries.forEach(geometry => geometry.dispose());

    originalMaterials.forEach(material => material.dispose());
    materials.forEach(material => material.dispose());
}

/**
 * Frames everything in the scene with an orthographic camera, renders it and
 * returns a PNG.
 *
 * @param {THREE.Scene} scene
 * @param {number} size
 * @returns {Promise<Blob>}
 */
function renderThumbnail(scene, size) {

    // Calculate combined world-space bounds.
    scene.updateMatrixWorld(true);

    const boundingBox = new THREE.Box3().setFromObject(scene);

    if (boundingBox.isEmpty()) {
        throw new Error('The model contains no renderable geometry.');
    }

    const center = boundingBox.getCenter(new THREE.Vector3());
    const dimensions = boundingBox.getSize(new THREE.Vector3());

    // Bounding-sphere radius, used for a safe camera distance.
    const sphereRadius = dimensions.length() * 0.5;

    if (!Number.isFinite(sphereRadius) || sphereRadius <= 0) {
        throw new Error('Invalid model dimensions.');
    }

    const distance = sphereRadius * 3;

    // Keep the entire model inside the camera clipping planes.
    const near = Math.max(distance - sphereRadius * 1.1, 0.000001);
    const far = distance + sphereRadius * 1.1;

    const camera = new THREE.OrthographicCamera(-1, 1, 1, -1, near, far);

    camera.position.copy(center).addScaledVector(VIEW_DIRECTION, distance);
    camera.lookAt(center);
    camera.updateMatrixWorld(true);

    // Camera orientation vectors.
    const cameraRight = new THREE.Vector3()
        .setFromMatrixColumn(camera.matrixWorld, 0)
        .normalize();

    const cameraUp = new THREE.Vector3()
        .setFromMatrixColumn(camera.matrixWorld, 1)
        .normalize();

    // Project all eight corners of the bounding box onto the camera plane.
    let projectedHalfWidth = 0;
    let projectedHalfHeight = 0;

    const { min, max } = boundingBox;
    const offset = new THREE.Vector3();

    for (const x of [min.x, max.x]) {
        for (const y of [min.y, max.y]) {
            for (const z of [min.z, max.z]) {

                offset.set(x, y, z).sub(center);

                projectedHalfWidth = Math.max(
                    projectedHalfWidth,
                    Math.abs(offset.dot(cameraRight))
                );

                projectedHalfHeight = Math.max(
                    projectedHalfHeight,
                    Math.abs(offset.dot(cameraUp))
                );
            }
        }
    }

    // Fit the model into a square thumbnail.
    const halfFrustumSize = Math.max(
        projectedHalfWidth,
        projectedHalfHeight
    ) * PADDING;

    camera.left = -halfFrustumSize;
    camera.right = halfFrustumSize;
    camera.top = halfFrustumSize;
    camera.bottom = -halfFrustumSize;

    camera.updateProjectionMatrix();

    // Render and export. setSize, render and toBlob all run synchronously,
    // so concurrent thumbnail requests cannot interleave on the shared
    // renderer (toBlob snapshots the canvas at the moment it is called).
    const renderer = getRenderer();

    renderer.setSize(size, size, false);
    renderer.render(scene, camera);

    return new Promise((resolve, reject) => {

        renderer.domElement.toBlob(blob => {

            if (!blob) {
                reject(new Error('Could not generate PNG thumbnail.'));
                return;
            }

            resolve(blob);

        }, 'image/png');
    });
}

// ---------------------------------------------------------------------------
// Public API
// ---------------------------------------------------------------------------

/**
 * Generates a PNG thumbnail from an uploaded 3D model.
 *
 * @param {File} file - Uploaded 3D model.
 * @param {number} size - Thumbnail width and height.
 * @returns {Promise<Blob>} Generated PNG image.
 */
export async function generateThumbnail(file, size = 512) {

    const models = [];
    const originalMaterials = new Set();

    try {

        // Validate input.
        if (!file || !(file instanceof File)) {
            throw new Error('A valid model file is required.');
        }

        validateSize(size);

        // Load model and Matcap texture.
        const model = await loadModel(file);
        models.push(model);

        const matcap = await getMatcapTexture();

        const scene = new THREE.Scene();
        scene.background = null;
        scene.add(model);

        // Replace model materials with Matcap materials.
        applyMatcap(model, matcap, originalMaterials);

        // "return await" so the cleanup below runs after the PNG exists.
        return await renderThumbnail(scene, size);

    } finally {
        disposeModels(models, originalMaterials);
    }
}

/**
 * Generates a PNG thumbnail of a complete assembly (several model files
 * rendered together at their original coordinates).
 *
 * @param {File[]} files - Uploaded 3D model files.
 * @param {number} size - Thumbnail width and height.
 * @returns {Promise<Blob>} Generated PNG image.
 */
export async function generateProjectThumbnail(files, size = 512) {

    const scene = new THREE.Scene();
    const models = [];
    const originalMaterials = new Set();

    try {

        // Validate input.
        if (!Array.isArray(files) || files.length === 0) {
            throw new Error('At least one model file is required.');
        }

        validateSize(size);

        const matcap = await getMatcapTexture();

        // Load all models without changing their original coordinates.
        for (const file of files) {

            if (!(file instanceof File)) {
                throw new Error('Every model must be a valid File.');
            }

            // The library can hold formats that cannot be rendered. Skip them
            // so the rest of the assembly still gets a thumbnail.
            if (!SUPPORTED_EXTENSIONS.includes(getExtension(file))) {
                console.warn(
                    `Skipping unsupported file in project thumbnail: ${file.name}`
                );
                continue;
            }

            const model = await loadModel(file);

            models.push(model);
            scene.add(model);
        }

        if (models.length === 0) {
            throw new Error(
                'None of the project files can be rendered. Supported formats: ' +
                `${SUPPORTED_EXTENSIONS.map(extension => `.${extension}`).join(', ')}.`
            );
        }

        // Replace model materials with Matcap materials.
        for (const model of models) {
            applyMatcap(model, matcap, originalMaterials);
        }

        // "return await" so the cleanup below runs after the PNG exists.
        return await renderThumbnail(scene, size);

    } finally {
        disposeModels(models, originalMaterials);
    }
}