import { CONFIG } from '../core/config.ts';
import type { EventBus } from '../core/events.ts';
import type { LifelessModel } from '../entities/lifelessModel.ts';
import type { Player } from '../entities/player.ts';
import type { CollisionSystem } from './collisionSystem.ts';

export interface EnemyStepInput {
  enemyX: number;
  enemyZ: number;
  playerX: number;
  playerZ: number;
  playerMoving: boolean;
  dt: number;
}

export function computeLifelessStep(input: EnemyStepInput): {
  nextX: number;
  nextZ: number;
  moving: boolean;
  caught: boolean;
  targetYaw: number;
} {
  const dx = input.playerX - input.enemyX;
  const dz = input.playerZ - input.enemyZ;
  const dist = Math.hypot(dx, dz);
  const targetYaw = Math.atan2(dx, dz);

  if (!input.playerMoving || dist > CONFIG.enemyActivationRadius) {
    return {
      nextX: input.enemyX,
      nextZ: input.enemyZ,
      moving: false,
      caught: dist <= CONFIG.enemyCatchRadius && input.playerMoving,
      targetYaw,
    };
  }

  if (dist <= CONFIG.enemyCatchRadius) {
    return {
      nextX: input.enemyX,
      nextZ: input.enemyZ,
      moving: false,
      caught: true,
      targetYaw,
    };
  }

  const invDist = 1 / (dist || 1);
  const step = Math.min(dist - CONFIG.enemyCatchRadius * 0.8, CONFIG.enemyMoveSpeed * input.dt);
  return {
    nextX: input.enemyX + dx * invDist * step,
    nextZ: input.enemyZ + dz * invDist * step,
    moving: true,
    caught: false,
    targetYaw,
  };
}

export class EnemyAISystem {
  private readonly pos2D = { x: 0, z: 0 };

  update(
    dt: number,
    enemies: readonly LifelessModel[],
    player: Player,
    collision: CollisionSystem,
    events: EventBus,
  ): void {
    let anyMoving = false;

    for (let i = 0; i < enemies.length; i++) {
      const enemy = enemies[i];
      const result = computeLifelessStep({
        enemyX: enemy.root.position.x,
        enemyZ: enemy.root.position.z,
        playerX: player.root.position.x,
        playerZ: player.root.position.z,
        playerMoving: player.isMoving,
        dt,
      });

      enemy.active = result.moving;

      if (result.moving) {
        anyMoving = true;
        this.pos2D.x = result.nextX;
        this.pos2D.z = result.nextZ;
        collision.resolveCircle(this.pos2D, CONFIG.enemyRadius);
        enemy.root.position.x = this.pos2D.x;
        enemy.root.position.z = this.pos2D.z;

        // Unrigged mannequin: stiff, jerky yaw snap + eerie lateral tilt
        enemy.root.rotation.y = result.targetYaw;
        enemy.wobblePhase += dt * 16;
        enemy.root.rotation.z = Math.sin(enemy.wobblePhase) * 0.06;
      } else {
        enemy.root.rotation.z = 0;
      }

      if (result.caught) {
        player.takeDamage(CONFIG.enemyDamage, events);
      }
    }

    events.emit('enemies:state', { anyMoving });
  }
}
