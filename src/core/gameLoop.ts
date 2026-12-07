import { CONFIG } from './config.ts';

export interface LoopCallbacks {
  fixedUpdate: (dt: number) => void;
  render: (alpha: number, frameDelta: number) => void;
}

export function stepAccumulator(
  accumulator: number,
  frameDelta: number,
  fixedDelta: number,
  maxDelta: number,
  onStep: (dt: number) => void,
): number {
  const clamped = Math.min(Math.max(frameDelta, 0), maxDelta);
  let next = accumulator + clamped;
  while (next >= fixedDelta) {
    onStep(fixedDelta);
    next -= fixedDelta;
  }
  return next;
}

export class GameLoop {
  private rafId: number | null = null;
  private lastTime = 0;
  private accumulator = 0;
  private paused = false;
  private readonly callbacks: LoopCallbacks;

  constructor(callbacks: LoopCallbacks) {
    this.callbacks = callbacks;
  }

  start(): void {
    if (this.rafId !== null) return;
    this.lastTime = performance.now();
    document.addEventListener('visibilitychange', this.handleVisibility);
    this.rafId = requestAnimationFrame(this.tick);
  }

  stop(): void {
    if (this.rafId !== null) {
      cancelAnimationFrame(this.rafId);
      this.rafId = null;
    }
    document.removeEventListener('visibilitychange', this.handleVisibility);
  }

  private handleVisibility = (): void => {
    this.paused = document.hidden;
    if (!this.paused) {
      this.lastTime = performance.now();
      this.accumulator = 0;
    }
  };

  private tick = (now: number): void => {
    this.rafId = requestAnimationFrame(this.tick);
    if (this.paused) return;

    const frameDelta = (now - this.lastTime) / 1000;
    this.lastTime = now;

    this.accumulator = stepAccumulator(
      this.accumulator,
      frameDelta,
      CONFIG.fixedDelta,
      CONFIG.maxFrameDelta,
      this.callbacks.fixedUpdate,
    );

    const alpha = this.accumulator / CONFIG.fixedDelta;
    this.callbacks.render(alpha, frameDelta);
  };
}
