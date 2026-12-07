export type ActionName =
  'forward' | 'backward' | 'left' | 'right' | 'sprint' | 'flashlight' | 'interact';

const DEFAULT_BINDINGS: Record<string, ActionName> = {
  KeyW: 'forward',
  ArrowUp: 'forward',
  KeyS: 'backward',
  ArrowDown: 'backward',
  KeyA: 'left',
  ArrowLeft: 'left',
  KeyD: 'right',
  ArrowRight: 'right',
  ShiftLeft: 'sprint',
  ShiftRight: 'sprint',
  KeyF: 'flashlight',
  KeyE: 'interact',
};

export class InputManager {
  private activeActions = new Set<ActionName>();
  private mouseDeltaX = 0;
  private mouseDeltaY = 0;
  private target: HTMLElement | null = null;

  attach(element: HTMLElement): void {
    this.target = element;
    window.addEventListener('keydown', this.onKeyDown);
    window.addEventListener('keyup', this.onKeyUp);
    window.addEventListener('blur', this.onBlur);
    element.addEventListener('mousemove', this.onMouseMove);
  }

  detach(): void {
    window.removeEventListener('keydown', this.onKeyDown);
    window.removeEventListener('keyup', this.onKeyUp);
    window.removeEventListener('blur', this.onBlur);
    this.target?.removeEventListener('mousemove', this.onMouseMove);
    this.target = null;
    this.activeActions.clear();
  }

  isActive(action: ActionName): boolean {
    return this.activeActions.has(action);
  }

  consumeMouseDelta(): { dx: number; dy: number } {
    const dx = this.mouseDeltaX;
    const dy = this.mouseDeltaY;
    this.mouseDeltaX = 0;
    this.mouseDeltaY = 0;
    return { dx, dy };
  }

  private onKeyDown = (e: KeyboardEvent): void => {
    const action = DEFAULT_BINDINGS[e.code];
    if (action) this.activeActions.add(action);
  };

  private onKeyUp = (e: KeyboardEvent): void => {
    const action = DEFAULT_BINDINGS[e.code];
    if (action) this.activeActions.delete(action);
  };

  private onMouseMove = (e: MouseEvent): void => {
    if (document.pointerLockElement === this.target) {
      this.mouseDeltaX += e.movementX;
      this.mouseDeltaY += e.movementY;
    }
  };

  private onBlur = (): void => {
    this.activeActions.clear();
  };
}
