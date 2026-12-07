import type * as THREE from 'three';

export class DebugOverlay {
  private readonly el: HTMLDivElement;
  private frames = 0;
  private elapsed = 0;
  private visible: boolean;

  constructor(container: HTMLElement, initiallyVisible = true) {
    this.visible = initiallyVisible;
    this.el = document.createElement('div');
    this.el.style.cssText = [
      'position:fixed',
      'top:10px',
      'left:10px',
      'padding:6px 10px',
      'background:rgba(0,0,0,0.65)',
      'color:#a7f3d0',
      'font:12px/1.4 monospace',
      'border-radius:4px',
      'pointer-events:none',
      'z-index:1000',
    ].join(';');
    this.el.style.display = this.visible ? 'block' : 'none';
    this.el.textContent = 'FPS: -- | Calls: --';
    container.appendChild(this.el);
  }

  toggle(): void {
    this.visible = !this.visible;
    this.el.style.display = this.visible ? 'block' : 'none';
  }

  update(frameDelta: number, renderer: THREE.WebGLRenderer): void {
    if (!this.visible) return;
    this.frames += 1;
    this.elapsed += frameDelta;
    if (this.elapsed >= 0.5) {
      const fps = Math.round(this.frames / this.elapsed);
      const calls = renderer.info.render.calls;
      this.el.textContent = `FPS: ${fps} | Draw Calls: ${calls}`;
      this.frames = 0;
      this.elapsed = 0;
    }
  }

  dispose(): void {
    this.el.remove();
  }
}
