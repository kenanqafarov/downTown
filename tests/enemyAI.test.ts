import { describe, expect, it } from 'vitest';
import { computeLifelessStep } from '../src/systems/enemyAISystem.ts';

describe('EnemyAISystem — motion-triggered lifeless models', () => {
  it('freezes enemy when player is stationary', () => {
    const res = computeLifelessStep({
      enemyX: 0,
      enemyZ: 5,
      playerX: 0,
      playerZ: 0,
      playerMoving: false,
      dt: 0.016,
    });
    expect(res.moving).toBe(false);
    expect(res.nextX).toBe(0);
    expect(res.nextZ).toBe(5);
  });

  it('advances enemy toward player when player is moving within radius', () => {
    const res = computeLifelessStep({
      enemyX: 0,
      enemyZ: 6,
      playerX: 0,
      playerZ: 0,
      playerMoving: true,
      dt: 0.1,
    });
    expect(res.moving).toBe(true);
    expect(res.nextZ).toBeLessThan(6);
  });

  it('triggers caught when within catchRadius while moving', () => {
    const res = computeLifelessStep({
      enemyX: 0,
      enemyZ: 0.5,
      playerX: 0,
      playerZ: 0,
      playerMoving: true,
      dt: 0.016,
    });
    expect(res.caught).toBe(true);
  });
});
