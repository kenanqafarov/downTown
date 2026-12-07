import * as THREE from 'three';
import { CONFIG } from '../core/config.ts';
import type { EventBus } from '../core/events.ts';

export class CollectibleKey {
  readonly root: THREE.Group;
  collected = false;

  constructor(visual: THREE.Group, x: number, z: number) {
    this.root = visual;
    this.root.position.set(x, 0, z);
  }

  update(dt: number, playerPos: THREE.Vector3): boolean {
    if (this.collected) return false;
    this.root.rotation.y += dt * 1.8;
    const dist = Math.hypot(playerPos.x - this.root.position.x, playerPos.z - this.root.position.z);
    if (dist <= CONFIG.keyPickupRadius) {
      this.collected = true;
      this.root.visible = false;
      return true;
    }
    return false;
  }

  reset(): void {
    this.collected = false;
    this.root.visible = true;
  }
}

export class ExitZone {
  readonly root: THREE.Group;
  private readonly setUnlockedVisual: (unlocked: boolean) => void;
  unlocked = false;

  constructor(
    visual: { group: THREE.Group; setUnlocked: (unlocked: boolean) => void },
    x: number,
    z: number,
  ) {
    this.root = visual.group;
    this.setUnlockedVisual = visual.setUnlocked;
    this.root.position.set(x, 0, z);
  }

  unlock(): void {
    if (this.unlocked) return;
    this.unlocked = true;
    this.setUnlockedVisual(true);
  }

  checkWin(playerPos: THREE.Vector3, events: EventBus): boolean {
    if (!this.unlocked) return false;
    const dist = Math.hypot(playerPos.x - this.root.position.x, playerPos.z - this.root.position.z);
    if (dist <= CONFIG.exitRadius) {
      events.emit('game:win', {});
      return true;
    }
    return false;
  }

  reset(): void {
    this.unlocked = false;
    this.setUnlockedVisual(false);
  }
}
