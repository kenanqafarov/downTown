import { describe, expect, it } from 'vitest';
import { CollisionSystem, createAABBFromCenter } from '../src/systems/collisionSystem.ts';

describe('CollisionSystem', () => {
  it('pushes circle out of AABB wall while allowing slide', () => {
    const cs = new CollisionSystem();
    cs.addWall(createAABBFromCenter(0, 0, 4, 2)); // x in [-2, 2], z in [-1, 1]

    const pos = { x: 0.5, z: 1.2 };
    cs.resolveCircle(pos, 0.5);
    expect(pos.x).toBeCloseTo(0.5, 4);
    expect(pos.z).toBeCloseTo(1.5, 4);
  });

  it('returns clipped distance for camera raycast against wall', () => {
    const cs = new CollisionSystem();
    cs.addWall(createAABBFromCenter(0, -5, 10, 2)); // z in [-6, -4]

    const hit = cs.raycastWallsXZ(0, 0, 0, -1, 10);
    expect(hit).toBeCloseTo(4.0, 4);

    const miss = cs.raycastWallsXZ(0, 0, 1, 0, 10);
    expect(miss).toBe(10);
  });
});
