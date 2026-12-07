import { CONFIG } from '../core/config.ts';
import type { EventBus } from '../core/events.ts';

export class HudOverlay {
  private readonly root: HTMLDivElement;
  private readonly hpBar: HTMLDivElement;
  private readonly staminaBar: HTMLDivElement;
  private readonly batteryBar: HTMLDivElement;
  private readonly keysText: HTMLDivElement;
  private readonly warningText: HTMLDivElement;
  private unsubs: Array<() => void> = [];

  constructor(container: HTMLElement, events: EventBus) {
    this.root = document.createElement('div');
    this.root.style.cssText = [
      'position:fixed',
      'inset:0',
      'pointer-events:none',
      'display:none',
      'z-index:500',
      'padding:18px',
      'box-sizing:border-box',
    ].join(';');

    this.root.innerHTML = `
      <div style="position:absolute;bottom:20px;left:20px;width:220px;background:rgba(10,12,18,0.72);padding:10px 12px;border-radius:6px;border:1px solid rgba(255,255,255,0.08)">
        <div style="font-size:11px;letter-spacing:1px;color:#9ca3af;margin-bottom:4px">HEALTH</div>
        <div style="height:8px;background:#1f2937;border-radius:4px;overflow:hidden;margin-bottom:8px">
          <div data-bar="hp" style="height:100%;width:100%;background:#ef4444;transition:width 0.1s"></div>
        </div>
        <div style="font-size:11px;letter-spacing:1px;color:#9ca3af;margin-bottom:4px">STAMINA</div>
        <div style="height:6px;background:#1f2937;border-radius:4px;overflow:hidden;margin-bottom:8px">
          <div data-bar="stamina" style="height:100%;width:100%;background:#38bdf8"></div>
        </div>
        <div style="font-size:11px;letter-spacing:1px;color:#9ca3af;margin-bottom:4px">FLASHLIGHT (F)</div>
        <div style="height:6px;background:#1f2937;border-radius:4px;overflow:hidden">
          <div data-bar="battery" style="height:100%;width:100%;background:#fbbf24"></div>
        </div>
      </div>
      <div data-keys style="position:absolute;top:18px;right:20px;background:rgba(10,12,18,0.75);padding:8px 14px;border-radius:6px;border:1px solid rgba(255,255,255,0.1);font-size:14px;font-weight:600;color:#fde68a">
        KEYS: 0 / ${CONFIG.totalKeys}
      </div>
      <div data-warning style="position:absolute;top:18px;left:50%;transform:translateX(-50%);font-size:13px;letter-spacing:1.5px;color:#fca5a5;opacity:0;transition:opacity 0.15s">
        THEY MOVE WHEN YOU MOVE
      </div>
      <div style="position:absolute;top:50%;left:50%;width:4px;height:4px;margin:-2px 0 0 -2px;border-radius:50%;background:rgba(255,255,255,0.45)"></div>
    `;

    container.appendChild(this.root);

    this.hpBar = this.root.querySelector('[data-bar="hp"]') as HTMLDivElement;
    this.staminaBar = this.root.querySelector('[data-bar="stamina"]') as HTMLDivElement;
    this.batteryBar = this.root.querySelector('[data-bar="battery"]') as HTMLDivElement;
    this.keysText = this.root.querySelector('[data-keys]') as HTMLDivElement;
    this.warningText = this.root.querySelector('[data-warning]') as HTMLDivElement;

    this.unsubs.push(
      events.on<{ health: number; stamina: number; battery: number }>('player:tick', (p) => {
        if (!p) return;
        this.hpBar.style.width = `${Math.max(0, p.health)}%`;
        this.staminaBar.style.width = `${Math.max(0, p.stamina)}%`;
        this.batteryBar.style.width = `${Math.max(0, p.battery)}%`;
      }),
      events.on<{ collected: number; total: number }>('keys:updated', (k) => {
        if (!k) return;
        this.keysText.textContent =
          k.collected >= k.total
            ? 'EXIT UNLOCKED — REACH THE GREEN GATE'
            : `KEYS: ${k.collected} / ${k.total}`;
      }),
      events.on<{ anyMoving: boolean }>('enemies:state', (s) => {
        this.warningText.style.opacity = s?.anyMoving ? '0.9' : '0';
      }),
    );
  }

  setVisible(visible: boolean): void {
    this.root.style.display = visible ? 'block' : 'none';
  }

  dispose(): void {
    for (const unsub of this.unsubs) unsub();
    this.unsubs = [];
    this.root.remove();
  }
}
