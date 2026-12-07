import * as THREE from 'three';
import { AssetLoader } from '../core/assetLoader.ts';
import { CONFIG } from '../core/config.ts';
import type { EventBus } from '../core/events.ts';
import type { InputManager } from '../core/input.ts';
import {
  createExitDoorMesh,
  createGrayboxKey,
  createGrayboxMannequin,
  createGrayboxPlayer,
  disposeGrayboxResources,
  normalizeModelToHeight,
} from '../entities/grayboxFactory.ts';
import { LifelessModel } from '../entities/lifelessModel.ts';
import { Player } from '../entities/player.ts';
import { CollectibleKey, ExitZone } from '../entities/worldProps.ts';
import { CameraSystem } from '../systems/cameraSystem.ts';
import { CollisionSystem, createAABBFromCenter } from '../systems/collisionSystem.ts';
import { EnemyAISystem } from '../systems/enemyAISystem.ts';

interface WallDef {
  x: number;
  z: number;
  w: number;
  d: number;
  h?: number;
}

const LEVEL_WALLS: readonly WallDef[] = [
  // Outer 48x48 boundary
  { x: 0, z: -24, w: 48, d: 1.2, h: 4.5 },
  { x: 0, z: 24, w: 48, d: 1.2, h: 4.5 },
  { x: -24, z: 0, w: 1.2, d: 48, h: 4.5 },
  { x: 24, z: 0, w: 1.2, d: 48, h: 4.5 },
  // Interior downtown alley blocks
  { x: -10, z: -10, w: 6, d: 6, h: 4.0 },
  { x: 10, z: -10, w: 6, d: 6, h: 4.0 },
  { x: -10, z: 10, w: 6, d: 6, h: 4.0 },
  { x: 10, z: 10, w: 6, d: 6, h: 4.0 },
  { x: 0, z: -2, w: 3.5, d: 3.5, h: 3.5 },
  { x: -17, z: 0, w: 3, d: 10, h: 4.0 },
  { x: 17, z: 0, w: 3, d: 10, h: 4.0 },
];

const KEY_SPAWNS: ReadonlyArray<[number, number]> = [
  [-18, -18],
  [18, -18],
  [18, 18],
];

const ENEMY_SPAWNS: ReadonlyArray<[number, number, number]> = [
  [-6, -6, 0.4],
  [6, -6, -0.4],
  [-15, -14, 1.2],
  [15, -14, -1.2],
  [0, -14, 0],
  [-14, 14, 0.8],
  [14, 14, -0.8],
];

export class GameScene {
  readonly scene = new THREE.Scene();
  readonly camera: THREE.PerspectiveCamera;
  readonly renderer: THREE.WebGLRenderer;

  private readonly collision = new CollisionSystem();
  private readonly cameraSystem = new CameraSystem();
  private readonly enemyAI = new EnemyAISystem();
  private readonly flashlight: THREE.SpotLight;
  private readonly flashlightTarget = new THREE.Object3D();

  private readonly floorGeo: THREE.PlaneGeometry;
  private readonly floorMat: THREE.MeshStandardMaterial;
  private readonly wallGeo: THREE.BoxGeometry;
  private readonly wallMat: THREE.MeshStandardMaterial;
  private readonly wallMeshes: THREE.InstancedMesh;

  private player!: Player;
  private readonly enemies: LifelessModel[] = [];
  private readonly keys: CollectibleKey[] = [];
  private exitZone!: ExitZone;
  private keysCollected = 0;
  private prevFlashlightKey = false;
  private ready = false;

  private readonly aimDir = new THREE.Vector3();

  constructor(
    container: HTMLElement,
    private readonly events: EventBus,
    private readonly assetLoader: AssetLoader,
  ) {
    this.scene.background = new THREE.Color(CONFIG.fogColor);
    this.scene.fog = new THREE.FogExp2(CONFIG.fogColor, CONFIG.fogDensity);

    const width = container.clientWidth || window.innerWidth;
    const height = container.clientHeight || window.innerHeight;
    this.camera = new THREE.PerspectiveCamera(62, width / height, 0.1, 80);

    this.renderer = new THREE.WebGLRenderer({ antialias: true });
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio, CONFIG.maxPixelRatio));
    this.renderer.setSize(width, height);
    this.renderer.shadowMap.enabled = true;
    this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    container.appendChild(this.renderer.domElement);

    const ambient = new THREE.AmbientLight(CONFIG.ambientColor, CONFIG.ambientIntensity);
    const moon = new THREE.DirectionalLight(0x4b5e80, 0.35);
    moon.position.set(12, 22, 8);
    this.scene.add(ambient, moon);

    this.flashlight = new THREE.SpotLight(
      CONFIG.flashlightColor,
      CONFIG.flashlightIntensity,
      CONFIG.flashlightDistance,
      CONFIG.flashlightAngle,
      CONFIG.flashlightPenumbra,
      1.4,
    );
    this.flashlight.castShadow = true;
    this.flashlight.shadow.mapSize.set(1024, 1024);
    this.scene.add(this.flashlight, this.flashlightTarget);
    this.flashlight.target = this.flashlightTarget;

    // Ground
    this.floorGeo = new THREE.PlaneGeometry(52, 52);
    this.floorMat = new THREE.MeshStandardMaterial({ color: 0x161922, roughness: 0.92 });
    const floor = new THREE.Mesh(this.floorGeo, this.floorMat);
    floor.rotation.x = -Math.PI / 2;
    floor.receiveShadow = true;
    this.scene.add(floor);

    // Instanced walls
    this.wallGeo = new THREE.BoxGeometry(1, 1, 1);
    this.wallMat = new THREE.MeshStandardMaterial({ color: 0x262b36, roughness: 0.85 });
    this.wallMeshes = new THREE.InstancedMesh(this.wallGeo, this.wallMat, LEVEL_WALLS.length);
    this.wallMeshes.castShadow = true;
    this.wallMeshes.receiveShadow = true;

    const dummy = new THREE.Object3D();
    LEVEL_WALLS.forEach((w, idx) => {
      const h = w.h ?? 4.0;
      dummy.position.set(w.x, h * 0.5, w.z);
      dummy.scale.set(w.w, h, w.d);
      dummy.updateMatrix();
      this.wallMeshes.setMatrixAt(idx, dummy.matrix);
      this.collision.addWall(createAABBFromCenter(w.x, w.z, w.w, w.d));
    });
    this.wallMeshes.instanceMatrix.needsUpdate = true;
    this.scene.add(this.wallMeshes);

    window.addEventListener('resize', this.onResize);
  }

  async initEntities(): Promise<void> {
    const playerVisual = await this.assetLoader.loadFBXOrFallback('/assets/player.fbx', () =>
      createGrayboxPlayer(),
    );
    normalizeModelToHeight(playerVisual, CONFIG.playerHeight);
    this.player = new Player(playerVisual, 0, 18);
    this.scene.add(this.player.root);

    for (const [ex, ez, yaw] of ENEMY_SPAWNS) {
      const visual = await this.assetLoader.loadFBXOrFallback('/assets/mannequin.fbx', () =>
        createGrayboxMannequin(),
      );
      normalizeModelToHeight(visual, CONFIG.enemyHeight);
      const enemy = new LifelessModel(visual, ex, ez, yaw);
      this.enemies.push(enemy);
      this.scene.add(enemy.root);
    }

    for (const [kx, kz] of KEY_SPAWNS) {
      const visual = await this.assetLoader.loadFBXOrFallback('/assets/key.fbx', () =>
        createGrayboxKey(),
      );
      const key = new CollectibleKey(visual, kx, kz);
      this.keys.push(key);
      this.scene.add(key.root);
    }

    this.exitZone = new ExitZone(createExitDoorMesh(), 0, -22.5);
    this.scene.add(this.exitZone.root);
    this.ready = true;
    this.events.emit('keys:updated', { collected: 0, total: CONFIG.totalKeys });
  }

  update(dt: number, input: InputManager): void {
    if (!this.ready) return;

    const fDown = input.isActive('flashlight');
    if (fDown && !this.prevFlashlightKey) {
      this.player.flashlightOn = !this.player.flashlightOn;
      this.events.emit('flashlight:toggle', { on: this.player.flashlightOn });
    }
    this.prevFlashlightKey = fDown;

    this.player.update(dt, input, this.cameraSystem.yaw, this.collision, this.events);
    this.cameraSystem.update(dt, this.camera, this.player.root.position, input, this.collision);
    this.updateFlashlight();
    this.enemyAI.update(dt, this.enemies, this.player, this.collision, this.events);

    for (let i = 0; i < this.keys.length; i++) {
      if (this.keys[i].update(dt, this.player.root.position)) {
        this.keysCollected += 1;
        this.events.emit('key:collected', {
          collected: this.keysCollected,
          total: CONFIG.totalKeys,
        });
        this.events.emit('keys:updated', {
          collected: this.keysCollected,
          total: CONFIG.totalKeys,
        });
        if (this.keysCollected >= CONFIG.totalKeys) {
          this.exitZone.unlock();
        }
      }
    }

    this.exitZone.checkWin(this.player.root.position, this.events);
  }

  private updateFlashlight(): void {
    const active = this.player.flashlightOn && this.player.battery > 0;
    this.flashlight.intensity = active
      ? this.player.battery < 15 && Math.random() < 0.15
        ? 1.5
        : CONFIG.flashlightIntensity
      : 0;

    this.flashlight.position.set(
      this.player.root.position.x,
      this.player.root.position.y + 1.45,
      this.player.root.position.z,
    );
    this.camera.getWorldDirection(this.aimDir);
    this.flashlightTarget.position.copy(this.flashlight.position).addScaledVector(this.aimDir, 10);
    this.flashlightTarget.updateMatrixWorld();
  }

  render(): void {
    this.renderer.render(this.scene, this.camera);
  }

  resetRun(): void {
    if (!this.ready) return;
    this.player.reset(0, 18);
    this.cameraSystem.yaw = 0;
    this.cameraSystem.pitch = 0.2;
    this.keysCollected = 0;
    for (const e of this.enemies) e.reset();
    for (const k of this.keys) k.reset();
    this.exitZone.reset();
    this.events.emit('keys:updated', { collected: 0, total: CONFIG.totalKeys });
  }

  private onResize = (): void => {
    const width = window.innerWidth;
    const height = window.innerHeight;
    this.camera.aspect = width / height;
    this.camera.updateProjectionMatrix();
    this.renderer.setSize(width, height);
  };

  dispose(): void {
    window.removeEventListener('resize', this.onResize);
    this.floorGeo.dispose();
    this.floorMat.dispose();
    this.wallGeo.dispose();
    this.wallMat.dispose();
    this.wallMeshes.dispose();
    disposeGrayboxResources();
    this.renderer.dispose();
    this.renderer.domElement.remove();
  }
}
