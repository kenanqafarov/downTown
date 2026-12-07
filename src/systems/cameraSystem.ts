import * as THREE from 'three';
import { CONFIG } from '../core/config.ts';
import type { InputManager } from '../core/input.ts';
import type { CollisionSystem } from './collisionSystem.ts';

export class CameraSystem {
  yaw = 0;
  pitch = 0.2;

  private readonly targetPos = new THREE.Vector3();
  private readonly desiredCamPos = new THREE.Vector3();

  update(
    dt: number,
    camera: THREE.PerspectiveCamera,
    playerPos: THREE.Vector3,
    input: InputManager,
    collision: CollisionSystem,
  ): void {
    const { dx, dy } = input.consumeMouseDelta();
    this.yaw -= dx * CONFIG.cameraSensitivity;
    this.pitch = Math.max(
      CONFIG.cameraPitchMin,
      Math.min(CONFIG.cameraPitchMax, this.pitch + dy * CONFIG.cameraSensitivity),
    );

    this.targetPos.set(playerPos.x, playerPos.y + CONFIG.cameraHeight, playerPos.z);

    const cosPitch = Math.cos(this.pitch);
    const offsetX = Math.sin(this.yaw) * cosPitch;
    const offsetY = Math.sin(this.pitch);
    const offsetZ = Math.cos(this.yaw) * cosPitch;

    const xzLen = Math.hypot(offsetX, offsetZ) || 1;
    const hitDist = collision.raycastWallsXZ(
      this.targetPos.x,
      this.targetPos.z,
      offsetX / xzLen,
      offsetZ / xzLen,
      CONFIG.cameraDistance * xzLen,
    );

    const safeDist = Math.max(
      CONFIG.cameraMinDistance,
      Math.min(CONFIG.cameraDistance, (hitDist - 0.3) / xzLen),
    );

    this.desiredCamPos.set(
      this.targetPos.x + offsetX * safeDist,
      Math.max(0.4, this.targetPos.y + offsetY * safeDist),
      this.targetPos.z + offsetZ * safeDist,
    );

    const t = 1 - Math.exp(-CONFIG.cameraFollowLerp * dt);
    camera.position.lerp(this.desiredCamPos, t);
    camera.lookAt(this.targetPos);
  }
}
