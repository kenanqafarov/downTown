export interface AABB2D {
  minX: number;
  maxX: number;
  minZ: number;
  maxZ: number;
}

export function createAABBFromCenter(cx: number, cz: number, width: number, depth: number): AABB2D {
  return {
    minX: cx - width * 0.5,
    maxX: cx + width * 0.5,
    minZ: cz - depth * 0.5,
    maxZ: cz + depth * 0.5,
  };
}

export class CollisionSystem {
  private readonly walls: AABB2D[] = [];

  addWall(aabb: AABB2D): void {
    this.walls.push(aabb);
  }

  clear(): void {
    this.walls.length = 0;
  }

  resolveCircle(pos: { x: number; z: number }, radius: number): void {
    for (let i = 0; i < this.walls.length; i++) {
      const w = this.walls[i];
      const closestX = Math.max(w.minX, Math.min(pos.x, w.maxX));
      const closestZ = Math.max(w.minZ, Math.min(pos.z, w.maxZ));

      const dx = pos.x - closestX;
      const dz = pos.z - closestZ;
      const distSq = dx * dx + dz * dz;

      if (distSq < radius * radius) {
        if (distSq > 1e-8) {
          const dist = Math.sqrt(distSq);
          const overlap = radius - dist;
          pos.x += (dx / dist) * overlap;
          pos.z += (dz / dist) * overlap;
        } else {
          const penLeft = Math.abs(pos.x - w.minX);
          const penRight = Math.abs(w.maxX - pos.x);
          const penTop = Math.abs(pos.z - w.minZ);
          const penBottom = Math.abs(w.maxZ - pos.z);
          const minPen = Math.min(penLeft, penRight, penTop, penBottom);
          if (minPen === penLeft) pos.x = w.minX - radius;
          else if (minPen === penRight) pos.x = w.maxX + radius;
          else if (minPen === penTop) pos.z = w.minZ - radius;
          else pos.z = w.maxZ + radius;
        }
      }
    }
  }

  raycastWallsXZ(ox: number, oz: number, dx: number, dz: number, maxDist: number): number {
    let closest = maxDist;
    for (let i = 0; i < this.walls.length; i++) {
      const w = this.walls[i];
      const t = intersectRayAABB2D(ox, oz, dx, dz, w, closest);
      if (t !== null && t < closest) {
        closest = t;
      }
    }
    return closest;
  }
}

function intersectRayAABB2D(
  ox: number,
  oz: number,
  dx: number,
  dz: number,
  b: AABB2D,
  maxT: number,
): number | null {
  let tmin = 0;
  let tmax = maxT;

  if (Math.abs(dx) < 1e-8) {
    if (ox < b.minX || ox > b.maxX) return null;
  } else {
    const invD = 1 / dx;
    let t1 = (b.minX - ox) * invD;
    let t2 = (b.maxX - ox) * invD;
    if (t1 > t2) {
      const tmp = t1;
      t1 = t2;
      t2 = tmp;
    }
    tmin = Math.max(tmin, t1);
    tmax = Math.min(tmax, t2);
    if (tmin > tmax) return null;
  }

  if (Math.abs(dz) < 1e-8) {
    if (oz < b.minZ || oz > b.maxZ) return null;
  } else {
    const invD = 1 / dz;
    let t1 = (b.minZ - oz) * invD;
    let t2 = (b.maxZ - oz) * invD;
    if (t1 > t2) {
      const tmp = t1;
      t1 = t2;
      t2 = tmp;
    }
    tmin = Math.max(tmin, t1);
    tmax = Math.min(tmax, t2);
    if (tmin > tmax) return null;
  }

  return tmin >= 0 && tmin <= maxT ? tmin : null;
}
