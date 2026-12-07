import * as THREE from 'three';

export class LifelessModel {
  readonly root = new THREE.Group();
  readonly spawnX: number;
  readonly spawnZ: number;
  wobblePhase: number;
  active = false;

  constructor(visual: THREE.Group, x: number, z: number, initialYaw = 0) {
    this.spawnX = x;
    this.spawnZ = z;
    this.wobblePhase = (x * 1.7 + z * 2.3) % (Math.PI * 2);
    this.root.add(visual);
    this.root.position.set(x, 0, z);
    this.root.rotation.y = initialYaw;
  }

  reset(): void {
    this.root.position.set(this.spawnX, 0, this.spawnZ);
    this.root.rotation.z = 0;
    this.active = false;
  }
}
