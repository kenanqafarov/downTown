import type { GameState } from '../core/stateMachine.ts';

export class MenuOverlay {
  private readonly root: HTMLDivElement;
  private readonly titleEl: HTMLHeadingElement;
  private readonly subtitleEl: HTMLParagraphElement;
  private readonly btnEl: HTMLButtonElement;

  constructor(container: HTMLElement, onPrimaryAction: () => void) {
    this.root = document.createElement('div');
    this.root.style.cssText = [
      'position:fixed',
      'inset:0',
      'display:flex',
      'flex-direction:column',
      'align-items:center',
      'justify-content:center',
      'background:rgba(5,7,10,0.84)',
      'z-index:800',
      'text-align:center',
      'padding:24px',
    ].join(';');

    this.root.innerHTML = `
      <div style="max-width:460px">
        <div style="font-size:12px;letter-spacing:3px;color:#9ca3af;margin-bottom:8px">DISTOPIA GAMES</div>
        <h1 data-title style="margin:0 0 12px;font-size:34px;letter-spacing:1px;color:#f3f4f6">STILLNESS</h1>
        <p data-sub style="margin:0 0 24px;color:#9ca3af;line-height:1.5;font-size:14px">
          Collect 3 keys and reach the exit. The lifeless figures advance only when you move.<br/>
          WASD: Move | Shift: Sprint | F: Flashlight | Mouse: Look (Click to Lock)
        </p>
        <button data-btn style="padding:12px 28px;font-size:15px;font-weight:600;border:none;border-radius:6px;background:#dc2626;color:#fff;cursor:pointer">
          START PROTOTYPE
        </button>
      </div>
    `;

    container.appendChild(this.root);
    this.titleEl = this.root.querySelector('[data-title]') as HTMLHeadingElement;
    this.subtitleEl = this.root.querySelector('[data-sub]') as HTMLParagraphElement;
    this.btnEl = this.root.querySelector('[data-btn]') as HTMLButtonElement;
    this.btnEl.addEventListener('click', onPrimaryAction);
  }

  syncState(state: GameState, winOutcome: boolean | null): void {
    if (state === 'Play') {
      this.root.style.display = 'none';
      return;
    }
    this.root.style.display = 'flex';
    if (state === 'Menu') {
      this.titleEl.textContent = 'STILLNESS';
      this.subtitleEl.innerHTML =
        'Collect 3 keys and reach the exit. The lifeless figures advance only when you move.<br/>WASD: Move | Shift: Sprint | F: Flashlight | Mouse: Look';
      this.btnEl.textContent = 'ENTER SECTOR';
      this.btnEl.style.background = '#dc2626';
    } else if (state === 'Pause') {
      this.titleEl.textContent = 'PAUSED';
      this.subtitleEl.textContent = 'Click below to lock cursor and resume.';
      this.btnEl.textContent = 'RESUME';
      this.btnEl.style.background = '#2563eb';
    } else if (state === 'GameOver') {
      this.titleEl.textContent = winOutcome ? 'ESCAPED' : 'CAUGHT';
      this.subtitleEl.textContent = winOutcome
        ? 'You unlocked the gate and escaped the sector.'
        : 'The lifeless figures closed the distance.';
      this.btnEl.textContent = 'PLAY AGAIN';
      this.btnEl.style.background = winOutcome ? '#059669' : '#dc2626';
    }
  }

  dispose(): void {
    this.root.remove();
  }
}
