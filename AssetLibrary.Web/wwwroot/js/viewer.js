import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';

import { OBJLoader } from 'three/addons/loaders/OBJLoader.js';
import { STLLoader } from 'three/addons/loaders/STLLoader.js';
import { FBXLoader } from 'three/addons/loaders/FBXLoader.js';

let scene;
let camera;
let perspectiveCamera;
let orthographicCamera;
let projectionMode = 'perspective';

let renderer;
let controls;
let currentModel = null;
let animationId = null;
let initialCameraPosition;
let isWireframe = false;
let gridHelper;
let isGridVisible = false;

let matcapTexture = null;
let matcapMaterial = null;
let matcapLoadingPromise = null;

// Incremented for every model load request, so a slow, outdated response
// can never replace a newer one.

let loadRequestId = 0;

const container = document.getElementById('modelViewerContainer');
const modalElement = document.getElementById('modelViewerModal');

async function loadMatcapMaterial() {

    if (matcapMaterial) {
        return matcapMaterial;
    }

    if (!matcapLoadingPromise) {

        matcapLoadingPromise = new THREE.TextureLoader()
            .loadAsync('/images/matcaps/basic_bright.png')
            .then(texture => {

                texture.colorSpace = THREE.SRGBColorSpace;

                matcapTexture = texture;

                matcapMaterial = new THREE.MeshMatcapMaterial({
                    matcap: matcapTexture,
                    color: 0xffffff,
                    wireframe: isWireframe
                });

                return matcapMaterial;
            })
            .catch(error => {

                matcapLoadingPromise = null;

                console.error('Failed to load MatCap texture:', error);

                throw error;
            });
    }

    return matcapLoadingPromise;
}

function initialiseViewer() {
    if (renderer) return;

    scene = new THREE.Scene();
    scene.background = new THREE.Color(0x202020);

    // Measurement reference grid
    gridHelper = new THREE.GridHelper(10, 10, 0x888888, 0x444444);
    gridHelper.visible = false;
    scene.add(gridHelper);

    isGridVisible = false;

    const width = Math.max(container.clientWidth, 1);
    const height = Math.max(container.clientHeight, 1);

    perspectiveCamera = new THREE.PerspectiveCamera(
        50,
        width / height,
        0.1,
        1000
    );

    orthographicCamera = new THREE.OrthographicCamera(
        -5,
        5,
        5,
        -5,
        0.1,
        1000
    );

    camera = perspectiveCamera;
    camera.position.set(3, 3, 5);

    initialCameraPosition = new THREE.Vector3(3, 3, 5);

    renderer = new THREE.WebGLRenderer({
        antialias: true
    });

    renderer.setPixelRatio(window.devicePixelRatio);
    renderer.setSize(container.clientWidth, container.clientHeight);

    container.appendChild(renderer.domElement);

    // Lighting
    scene.add(new THREE.AmbientLight(0xffffff, 1.5));

    const directionalLight = new THREE.DirectionalLight(0xffffff, 2);
    directionalLight.position.set(5, 5, 5);
    scene.add(directionalLight);

    // Camera controls
    controls = new OrbitControls(camera, renderer.domElement);
    controls.enableDamping = true;

    updateProjectionButton();
    startAnimation();
}

function animate() {
    animationId = requestAnimationFrame(animate);

    controls.update();
    renderer.render(scene, camera);
}

// Safe to call repeatedly; only one render loop ever runs.
function startAnimation() {
    if (animationId === null && renderer) {
        animate();
    }
}

// Stop rendering while the modal is hidden, so the GPU is not busy
// drawing a viewer nobody can see.
function stopAnimation() {
    if (animationId !== null) {
        cancelAnimationFrame(animationId);
        animationId = null;
    }
}

// Dispose materials and their textures, except the shared MatCap material.
function disposeMaterials(materials) {

    const textures = new Set();

    materials.forEach(material => {

        if (!material || material === matcapMaterial) {
            return;
        }

        Object.values(material).forEach(value => {

            if (value?.isTexture) {
                textures.add(value);
            }

        });

    });

    textures.forEach(texture => texture.dispose());

    materials.forEach(material => {

        if (material && material !== matcapMaterial) {
            material.dispose();
        }

    });
}


// Release the GPU resources used by a model.
function disposeObject(object) {

    const geometries = new Set();
    const materials = new Set();

    object.traverse(child => {

        if (!child.isMesh) return;

        if (child.geometry) {
            geometries.add(child.geometry);
        }

        const objectMaterials = Array.isArray(child.material)
            ? child.material
            : [child.material];

        objectMaterials.forEach(material => {
            if (material) {
                materials.add(material);
            }
        });

    });

    geometries.forEach(geometry => geometry.dispose());

    disposeMaterials(materials);
}


// Replace imported materials with the shared MatCap material.
function applyMatcapMaterial(object) {

    const originalMaterials = new Set();

    object.traverse(child => {

        if (!child.isMesh) return;

        // Ensure geometry has normals for correct MatCap shading.
        if (child.geometry &&
            !child.geometry.attributes.normal) {

            child.geometry.computeVertexNormals();
        }

        const oldMaterials = Array.isArray(child.material)
            ? child.material
            : [child.material];

        oldMaterials.forEach(material => {
            if (material) {
                originalMaterials.add(material);
            }
        });

        child.material = matcapMaterial;

    });

    // Release the imported materials after replacing them.
    disposeMaterials(originalMaterials);
}

function clearCurrentModel() {
    if (!currentModel) return;

    scene.remove(currentModel);
    disposeObject(currentModel);
    currentModel = null;
}

// Apply the current wireframe setting to every mesh under an object.
function applyWireframe(object) {
    object.traverse(child => {

        if (!child.isMesh) return;

        const materials = Array.isArray(child.material)
            ? child.material
            : [child.material];

        materials.forEach(material => {
            if (material) {
                material.wireframe = isWireframe;
            }
        });
    });
}

function resizeViewer() {
    if (!renderer || !perspectiveCamera || !orthographicCamera) return;

    const width = Math.max(container.clientWidth, 1);
    const height = Math.max(container.clientHeight, 1);
    const aspect = width / height;

    perspectiveCamera.aspect = aspect;
    perspectiveCamera.updateProjectionMatrix();

    const halfHeight = Math.max(
        Math.abs(orthographicCamera.top),
        Math.abs(orthographicCamera.bottom),
        0.1
    );

    orthographicCamera.left = -halfHeight * aspect;
    orthographicCamera.right = halfHeight * aspect;
    orthographicCamera.top = halfHeight;
    orthographicCamera.bottom = -halfHeight;
    orthographicCamera.updateProjectionMatrix();

    renderer.setSize(width, height);
}

// Fit the orthographic camera around the currently loaded model.
function updateOrthographicFrustum() {
    if (!orthographicCamera) return;

    const aspect = Math.max(container.clientWidth, 1) /
        Math.max(container.clientHeight, 1);

    let halfHeight = 5;

    if (currentModel) {
        const box = new THREE.Box3().setFromObject(currentModel);
        const size = box.getSize(new THREE.Vector3());
        const maxDimension = Math.max(size.x, size.y, size.z);

        if (maxDimension > 0) {
            halfHeight = maxDimension * 0.65;
        }
    }

    orthographicCamera.left = -halfHeight * aspect;
    orthographicCamera.right = halfHeight * aspect;
    orthographicCamera.top = halfHeight;
    orthographicCamera.bottom = -halfHeight;
    orthographicCamera.near = 0.001;
    orthographicCamera.far = 100000;

    // OrbitControls zooms an orthographic camera through its zoom property.
    // Reset it, otherwise a refit keeps the old zoom level.
    orthographicCamera.zoom = 1;

    orthographicCamera.updateProjectionMatrix();
}

function updateProjectionButton() {
    const button = document.getElementById('toggleProjection');
    if (!button) return;

    // The label indicates the projection the user can switch to.
    button.textContent = projectionMode === 'perspective'
        ? 'Orthographic'
        : 'Perspective';
}

function setProjection(mode) {
    if (!controls || !renderer) return;
    if (mode !== 'perspective' && mode !== 'orthographic') return;
    if (mode === projectionMode) return;

    const target = controls.target.clone();
    const direction = camera.position.clone().sub(target);

    camera = mode === 'orthographic'
        ? orthographicCamera
        : perspectiveCamera;

    camera.position.copy(target).add(direction);
    camera.up.set(0, 1, 0);
    camera.lookAt(target);

    projectionMode = mode;

    if (mode === 'orthographic') {
        updateOrthographicFrustum();
    } else {
        perspectiveCamera.aspect = Math.max(container.clientWidth, 1) /
            Math.max(container.clientHeight, 1);
        perspectiveCamera.updateProjectionMatrix();
    }

    // OrbitControls must be recreated for the newly active camera.
    controls.dispose();
    controls = new OrbitControls(camera, renderer.domElement);
    controls.enableDamping = true;
    controls.target.copy(target);
    controls.update();

    updateProjectionButton();
}

// Fit the camera to the model's bounding box
function fitCameraToModel(model) {
    const box = new THREE.Box3().setFromObject(model);
    const center = box.getCenter(new THREE.Vector3());
    const size = box.getSize(new THREE.Vector3());
    const maxDimension = Math.max(size.x, size.y, size.z);

    if (maxDimension === 0) return;

    const direction = new THREE.Vector3(3, 2, 3).normalize();

    const fitHeightDistance = maxDimension / (
        2 * Math.tan(THREE.MathUtils.degToRad(perspectiveCamera.fov / 2))
    );
    const perspectiveDistance = fitHeightDistance * 1.5;

    const distance = projectionMode === 'orthographic'
        ? maxDimension * 2.5
        : perspectiveDistance;

    camera.position.copy(center).add(
        direction.clone().multiplyScalar(distance)
    );
    camera.lookAt(center);
    controls.target.copy(center);

    perspectiveCamera.near = Math.max(perspectiveDistance / 1000, 0.001);
    perspectiveCamera.far = Math.max(perspectiveDistance * 100, 1000);
    perspectiveCamera.updateProjectionMatrix();

    if (projectionMode === 'orthographic') {
        updateOrthographicFrustum();
    }

    controls.update();
}

// Set the camera view to a specific orientation
function setCameraView(view) {
    if (!currentModel || !camera || !controls) return;

    // Preset views always use orthographic projection.
    setProjection('orthographic');

    // Refit the frustum so a preset view also resets any previous zoom.
    updateOrthographicFrustum();

    // Get the centre and size of the current model.
    const box = new THREE.Box3().setFromObject(currentModel);
    const center = box.getCenter(new THREE.Vector3());
    const size = box.getSize(new THREE.Vector3());

    const maxDimension = Math.max(size.x, size.y, size.z);
    if (maxDimension === 0) return;

    // Calculate a suitable viewing distance.
    const distance = maxDimension * 2.5;

    let direction;

    switch (view) {
        case 'front':
            direction = new THREE.Vector3(0, 0, 1);
            break;

        case 'side':
            direction = new THREE.Vector3(1, 0, 0);
            break;

        case 'top':
            direction = new THREE.Vector3(0, 1, 0);
            break;

        case 'isometric':
            direction = new THREE.Vector3(3, 2, 3).normalize();
            break;

        default:
            return;
    }

    camera.position.copy(center).add(
        direction.multiplyScalar(distance)
    );

    // Avoid the up vector becoming parallel to the viewing direction in Top view.
    camera.up.set(0, 1, 0);
    if (view === 'top') {
        camera.up.set(0, 0, -1);
    }

    controls.target.copy(center);
    camera.lookAt(center);
    controls.update();
}

// Initialise when the Bootstrap modal is fully visible
modalElement.addEventListener('shown.bs.modal', () => {
    initialiseViewer();
    resizeViewer();
    startAnimation();

    window.dispatchEvent(new Event('viewer-ready'));
});

// Pause rendering while the modal is closed.
modalElement.addEventListener('hidden.bs.modal', stopAnimation);

window.addEventListener('resize', resizeViewer);

// Reset camera view when the reset button is clicked
document.getElementById('resetView').addEventListener('click', () => {
    console.log('Reset View clicked');

    if (!camera || !controls) {
        console.log('Viewer is not initialised yet');
        return;
    }

    setProjection('perspective');

    if (currentModel) {
        fitCameraToModel(currentModel);
    } else {
        camera.position.set(3, 3, 5);
        controls.target.set(0, 0, 0);
        camera.lookAt(0, 0, 0);
        controls.update();
    }
});

// Toggle wireframe mode
document.getElementById('toggleWireframe').addEventListener('click', () => {
    if (!scene) return;

    isWireframe = !isWireframe;

    applyWireframe(scene);

    document.getElementById('toggleWireframe').textContent =
        isWireframe ? 'Solid View' : 'Wireframe';
});

// Toggle grid visibility
document.getElementById('toggleGrid').addEventListener('click', () => {
    if (!gridHelper) return;

    isGridVisible = !isGridVisible;
    gridHelper.visible = isGridVisible;

    document.getElementById('toggleGrid').textContent =
        isGridVisible ? 'Hide Grid' : 'Show Grid';
});

// Set camera views
document.getElementById('viewFront').addEventListener('click', () => {
    setCameraView('front');
});

document.getElementById('viewSide').addEventListener('click', () => {
    setCameraView('side');
});

document.getElementById('viewTop').addEventListener('click', () => {
    setCameraView('top');
});

document.getElementById('viewIsometric').addEventListener('click', () => {
    setCameraView('isometric');
});

// Toggle between perspective and orthographic projection.
document.getElementById('toggleProjection')?.addEventListener('click', () => {
    setProjection(
        projectionMode === 'perspective' ? 'orthographic' : 'perspective'
    );
});

// Load a 3D model based on its file extension
function loadModel(url, extension, requestId) {

    const fileExtension = extension.toLowerCase().replace('.', '');
    const statusElement = document.getElementById('viewerStatus');

    let loader;

    // Select the appropriate model loader.
    switch (fileExtension) {

        case 'obj':
            loader = new OBJLoader();
            break;

        case 'stl':
            loader = new STLLoader();
            break;

        case 'fbx':
            loader = new FBXLoader();
            break;

        default:
            console.error('Unsupported model format:', extension);

            if (statusElement) {
                statusElement.textContent = 'Unsupported model format.';
            }

            return;
    }

    // Show loading status.
    if (statusElement) {
        statusElement.textContent =
            `Loading ${extension.toUpperCase()} model...`;
    }

    loader.load(

        // Model URL.
        url,

        // Successful loading.
        async function (loadedObject) {

            // STLLoader returns geometry rather than an Object3D.
            // Convert it into a mesh.
            const loadedModel = fileExtension === 'stl'
                ? new THREE.Mesh(
                    loadedObject,
                    new THREE.MeshStandardMaterial({
                        color: 0xaaaaaa,
                        metalness: 0.2,
                        roughness: 0.7
                    })
                )
                : loadedObject;

            // Discard outdated model requests.
            if (requestId !== loadRequestId) {
                disposeObject(loadedModel);
                return;
            }

            // Load the shared MatCap material.
            try {
                await loadMatcapMaterial();
            }
            catch (error) {

                disposeObject(loadedModel);

                if (requestId !== loadRequestId) {
                    return;
                }

                console.error('MatCap loading failed:', error);

                if (statusElement) {
                    statusElement.textContent =
                        'Failed to load model appearance.';
                }

                return;
            }

            // Check again because another asset may have been selected
            // while the MatCap texture was loading.
            if (requestId !== loadRequestId) {
                disposeObject(loadedModel);
                return;
            }

            // Remove and dispose the previously loaded model.
            clearCurrentModel();

            // Assign the newly loaded model.
            currentModel = loadedModel;

            // Replace imported materials with the shared MatCap material.
            applyMatcapMaterial(currentModel);

            // Keep the wireframe setting synchronized.
            applyWireframe(currentModel);

            // Add the model to the scene.
            scene.add(currentModel);

            // Automatically centre the camera and fit the model.
            fitCameraToModel(currentModel);

            console.log('3D model loaded successfully:', extension);

            // Update status.
            if (statusElement) {
                statusElement.textContent =
                    'Model loaded successfully.';
            }
        },

        // Loading progress.
        function (xhr) {

            if (requestId !== loadRequestId) {
                return;
            }

            if (statusElement && xhr.total > 0) {

                const percentage = Math.round(
                    (xhr.loaded / xhr.total) * 100
                );

                statusElement.textContent =
                    `Loading model... ${percentage}%`;
            }
        },

        // Loading error.
        function (error) {

            if (requestId !== loadRequestId) {
                return;
            }

            console.error('Error loading 3D model:', error);

            if (statusElement) {
                statusElement.textContent =
                    'Failed to load model. Please try again.';
            }
        }
    );
}

// Listen for a selected asset from the Razor view.
window.addEventListener('load-asset-model', async function (event) {
    const requestId = ++loadRequestId;

    const assetId = event.detail.assetId;
    const previewUrl = event.detail.previewUrl;

    const statusElement = document.getElementById('viewerStatus');

    try {
        statusElement.textContent = 'Waiting for viewer...';

        // Wait until the Three.js scene is initialized.
        if (!scene) {
            await new Promise(resolve => {
                window.addEventListener('viewer-ready', resolve, { once: true });
            });
        }

        // A newer asset was selected while waiting.
        if (requestId !== loadRequestId) return;

        // Don't keep showing the previous asset while the new one loads.
        clearCurrentModel();

        statusElement.textContent = 'Loading model information...';

        const response = await fetch(
            `${previewUrl}?id=${encodeURIComponent(assetId)}`
        );

        if (!response.ok) {
            throw new Error('Could not retrieve model information.');
        }

        const modelInfo = await response.json();

        if (requestId !== loadRequestId) return;

        statusElement.textContent = `Loading ${modelInfo.fileName}...`;

        loadModel(modelInfo.url, modelInfo.extension, requestId);

    } catch (error) {
        if (requestId !== loadRequestId) return;

        console.error('Model preview error:', error);
        statusElement.textContent = 'Failed to load model.';
    }
});