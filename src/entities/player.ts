import * as THREE from 'three';
import { CONFIG } from '../core/config.ts';
import type { EventBus } from '../core/events.ts';
import type { InputManager } from '../core/input.ts';
import type { CollisionSystem } from '../systems/collisionSystem.ts';

export class Player {
  readonly root = new THREE.Group();
  health: number = CONFIG.playerMaxHealth;
  stamina: number = CONFIG.staminaMax;
  battery: number = CONFIG.batteryMax;
  flashlightOn = true;
  isMoving = false;
  invulnTimer = 0;

  private readonly moveDir = new THREE.Vector3();
  private readonly pos2D = { x: 0, z: 0 };

  constructor(visual: THREE.Group, startX: number, startZ: number) {
    this.root.add(visual);
    this.root.position.set(startX, 0, startZ);
  }

  update(
    dt: number,
    input: InputManager,
    cameraYaw: number,
    collision: CollisionSystem,
    events: EventBus,
  ): void {
    if (this.invulnTimer > 0) {
      this.invulnTimer = Math.max(0, this.invulnTimer - dt);
    }

    let forward = 0;
    let strafe = 0;
    if (input.isActive('forward')) forward += 1;
    if (input.isActive('backward')) forward -= 1;
    if (input.isActive('right')) strafe += 1;
    if (input.isActive('left')) strafe -= 1;

    const hasInput = forward !== 0 || strafe !== 0;
    const wantsSprint = hasInput && input.isActive('sprint') && this.stamina > 1;
    const speed = wantsSprint ? CONFIG.sprintSpeed : CONFIG.walkSpeed;

    if (wantsSprint) {
      this.stamina = Math.max(0, this.stamina - CONFIG.staminaDrainPerSec * dt);
    } else {
      this.stamina = Math.min(CONFIG.staminaMax, this.stamina + CONFIG.staminaRegenPerSec * dt);
    }

    if (this.flashlightOn && this.battery > 0) {
      this.battery = Math.max(0, this.battery - CONFIG.batteryDrainPerSec * dt);
    }

    if (hasInput) {
      const sinYaw = Math.sin(cameraYaw);
      const cosYaw = Math.cos(cameraYaw);
      // Camera forward in XZ is (-sinYaw, -cosYaw); right is (cosYaw, -sinYaw)
      const worldX = -sinYaw * forward + cosYaw * strafe;
      const worldZ = -cosYaw * forward - sinYaw * strafe;
      const len = Math.hypot(worldX, worldZ) || 1;
      this.moveDir.set(worldX / len, 0, worldZ / len);

      this.pos2D.x = this.root.position.x + this.moveDir.x * speed * dt;
      this.pos2D.z = this.root.position.z + this.moveDir.z * speed * dt;
      collision.resolveCircle(this.pos2D, CONFIG.playerRadius);

      const movedDist = Math.hypot(
        this.pos2D.x - this.root.position.x,
        this.pos2D.z - this.root.position.z,
      );
      this.root.position.x = this.pos2D.x;
      this.root.position.z = this.pos2D.z;

      const targetAngle = Math.atan2(this.moveDir.x, this.moveDir.z);
      this.root.rotation.y = targetAngle;

      this.isMoving = movedDist / dt > CONFIG.movingThreshold;
    } else {
      this.isMoving = false;
    }

    events.emit('player:tick', {
      health: this.health,
      stamina: this.stamina,
      battery: this.battery,
      isMoving: this.isMoving,
    });
  }

  takeDamage(amount: number, events: EventBus): boolean {
    if (this.invulnTimer > 0 || this.health <= 0) return false;
    this.health = Math.max(0, this.health - amount);
    this.invulnTimer = CONFIG.playerInvulnSec;
    events.emit('player:damaged', { health: this.health });
    if (this.health <= 0) {
      events.emit('game:lose', { reason: 'caught' });
    }
    return true;
  }

  reset(startX: number, startZ: number): void {
    this.root.position.set(startX, 0, startZ);
    this.root.rotation.y = 0;
    this.health = CONFIG.playerMaxHealth;
    this.stamina = CONFIG.staminaMax;
    this.battery = CONFIG.batteryMax;
    this.flashlightOn = true;
    this.isMoving = false;
    this.invulnTimer = 0;
  }
}
