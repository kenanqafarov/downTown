import * as THREE from 'three';
import { FBXLoader } from 'three/examples/jsm/loaders/FBXLoader.js';

export class AssetLoader {
  private readonly fbxLoader = new FBXLoader();
  private readonly cache = new Map<string, THREE.Group>();

  async loadFBXOrFallback(url: string, createFallback: () => THREE.Group): Promise<THREE.Group> {
    const cached = this.cache.get(url);
    if (cached) {
      return cached.clone();
    }

    try {
      const group = await this.fbxLoader.loadAsync(url);
      this.cache.set(url, group);
      return group.clone();
    } catch {
      const fallback = createFallback();
      this.cache.set(url, fallback);
      return fallback.clone();
    }
  }

  clear(): void {
    this.cache.clear();
  }
}
