import * as THREE from 'three';
import { CONFIG } from '../core/config.ts';

interface SharedResources {
  playerGeo: THREE.CapsuleGeometry;
  playerHeadGeo: THREE.SphereGeometry;
  playerMat: THREE.MeshStandardMaterial;
  mannequinBodyGeo: THREE.CylinderGeometry;
  mannequinHeadGeo: THREE.SphereGeometry;
  mannequinArmGeo: THREE.BoxGeometry;
  mannequinMat: THREE.MeshStandardMaterial;
  keyGeo: THREE.OctahedronGeometry;
  keyMat: THREE.MeshStandardMaterial;
  exitGeo: THREE.BoxGeometry;
  exitLockedMat: THREE.MeshStandardMaterial;
  exitOpenMat: THREE.MeshStandardMaterial;
}

let shared: SharedResources | null = null;

function getShared(): SharedResources {
  if (shared) return shared;
  shared = {
    playerGeo: new THREE.CapsuleGeometry(0.28, 1.0, 6, 12),
    playerHeadGeo: new THREE.SphereGeometry(0.2, 12, 10),
    playerMat: new THREE.MeshStandardMaterial({ color: 0x3b82f6, roughness: 0.7 }),
    mannequinBodyGeo: new THREE.CylinderGeometry(0.22, 0.26, 1.35, 10),
    mannequinHeadGeo: new THREE.SphereGeometry(0.19, 10, 8),
    mannequinArmGeo: new THREE.BoxGeometry(0.12, 0.7, 0.12),
    mannequinMat: new THREE.MeshStandardMaterial({
      color: 0xd1d5db,
      roughness: 0.45,
      metalness: 0.05,
    }),
    keyGeo: new THREE.OctahedronGeometry(0.28, 0),
    keyMat: new THREE.MeshStandardMaterial({
      color: 0xfbbf24,
      emissive: 0x92400e,
      emissiveIntensity: 0.7,
      roughness: 0.25,
      metalness: 0.8,
    }),
    exitGeo: new THREE.BoxGeometry(2.4, 3.0, 0.4),
    exitLockedMat: new THREE.MeshStandardMaterial({
      color: 0x991b1b,
      emissive: 0x450a0a,
      roughness: 0.6,
    }),
    exitOpenMat: new THREE.MeshStandardMaterial({
      color: 0x10b981,
      emissive: 0x065f46,
      roughness: 0.4,
    }),
  };
  return shared;
}

export function createGrayboxPlayer(): THREE.Group {
  const r = getShared();
  const group = new THREE.Group();
  const body = new THREE.Mesh(r.playerGeo, r.playerMat);
  body.position.y = 0.82;
  body.castShadow = true;
  body.receiveShadow = true;

  const head = new THREE.Mesh(r.playerHeadGeo, r.playerMat);
  head.position.y = 1.6;
  head.castShadow = true;

  group.add(body, head);
  return group;
}

export function createGrayboxMannequin(): THREE.Group {
  const r = getShared();
  const group = new THREE.Group();

  const body = new THREE.Mesh(r.mannequinBodyGeo, r.mannequinMat);
  body.position.y = 0.72;
  body.castShadow = true;
  body.receiveShadow = true;

  const head = new THREE.Mesh(r.mannequinHeadGeo, r.mannequinMat);
  head.position.y = 1.6;
  head.castShadow = true;

  const leftArm = new THREE.Mesh(r.mannequinArmGeo, r.mannequinMat);
  leftArm.position.set(-0.32, 0.98, 0);
  leftArm.castShadow = true;

  const rightArm = new THREE.Mesh(r.mannequinArmGeo, r.mannequinMat);
  rightArm.position.set(0.32, 0.98, 0);
  rightArm.castShadow = true;

  group.add(body, head, leftArm, rightArm);
  return group;
}

export function createGrayboxKey(): THREE.Group {
  const r = getShared();
  const group = new THREE.Group();
  const mesh = new THREE.Mesh(r.keyGeo, r.keyMat);
  mesh.position.y = 0.9;
  mesh.castShadow = true;
  group.add(mesh);
  return group;
}

export function createExitDoorMesh(): {
  group: THREE.Group;
  setUnlocked: (unlocked: boolean) => void;
} {
  const r = getShared();
  const group = new THREE.Group();
  const mesh = new THREE.Mesh(r.exitGeo, r.exitLockedMat);
  mesh.position.y = 1.5;
  mesh.castShadow = true;
  mesh.receiveShadow = true;
  group.add(mesh);

  return {
    group,
    setUnlocked: (unlocked: boolean) => {
      mesh.material = unlocked ? r.exitOpenMat : r.exitLockedMat;
    },
  };
}

export function normalizeModelToHeight(
  group: THREE.Group,
  targetHeight: number = CONFIG.playerHeight,
): THREE.Group {
  const box = new THREE.Box3().setFromObject(group);
  const size = new THREE.Vector3();
  box.getSize(size);
  if (size.y > 0.001) {
    const scale = targetHeight / size.y;
    group.scale.multiplyScalar(scale);
  }
  const scaledBox = new THREE.Box3().setFromObject(group);
  group.position.y -= scaledBox.min.y;
  group.traverse((child) => {
    if ((child as THREE.Mesh).isMesh) {
      child.castShadow = true;
      child.receiveShadow = true;
    }
  });
  return group;
}

export function disposeGrayboxResources(): void {
  if (!shared) return;
  shared.playerGeo.dispose();
  shared.playerHeadGeo.dispose();
  shared.playerMat.dispose();
  shared.mannequinBodyGeo.dispose();
  shared.mannequinHeadGeo.dispose();
  shared.mannequinArmGeo.dispose();
  shared.mannequinMat.dispose();
  shared.keyGeo.dispose();
  shared.keyMat.dispose();
  shared.exitGeo.dispose();
  shared.exitLockedMat.dispose();
  shared.exitOpenMat.dispose();
  shared = null;
}
