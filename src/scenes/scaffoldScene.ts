import * as THREE from 'three';
import { CONFIG } from '../core/config.ts';

export class ScaffoldScene {
  readonly scene = new THREE.Scene();
  readonly camera: THREE.PerspectiveCamera;
  readonly renderer: THREE.WebGLRenderer;
  private readonly cube: THREE.Mesh;
  private readonly cubeGeo: THREE.BoxGeometry;
  private readonly cubeMat: THREE.MeshStandardMaterial;

  constructor(container: HTMLElement) {
    this.scene.background = new THREE.Color(0x0b0d12);
    this.scene.fog = new THREE.FogExp2(0x0b0d12, 0.08);

    const width = container.clientWidth || window.innerWidth;
    const height = container.clientHeight || window.innerHeight;

    this.camera = new THREE.PerspectiveCamera(60, width / height, 0.1, 100);
    this.camera.position.set(0, 1.5, 4);

    this.renderer = new THREE.WebGLRenderer({ antialias: true });
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio, CONFIG.maxPixelRatio));
    this.renderer.setSize(width, height);
    container.appendChild(this.renderer.domElement);

    const ambient = new THREE.AmbientLight(0x40485a, 1.2);
    const dirLight = new THREE.DirectionalLight(0xe2e8f0, 2.0);
    dirLight.position.set(3, 5, 4);
    this.scene.add(ambient, dirLight);

    this.cubeGeo = new THREE.BoxGeometry(1, 1, 1);
    this.cubeMat = new THREE.MeshStandardMaterial({ color: 0x64748b, roughness: 0.6 });
    this.cube = new THREE.Mesh(this.cubeGeo, this.cubeMat);
    this.scene.add(this.cube);

    window.addEventListener('resize', this.onResize);
  }

  update(dt: number): void {
    this.cube.rotation.x += dt * 0.7;
    this.cube.rotation.y += dt * 1.1;
  }

  render(): void {
    this.renderer.render(this.scene, this.camera);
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
    this.cubeGeo.dispose();
    this.cubeMat.dispose();
    this.renderer.dispose();
    this.renderer.domElement.remove();
  }
}
