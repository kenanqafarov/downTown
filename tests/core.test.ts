import { describe, expect, it, vi } from 'vitest';
import { EventBus } from '../src/core/events.ts';
import { stepAccumulator } from '../src/core/gameLoop.ts';
import { StateMachine } from '../src/core/stateMachine.ts';

describe('EventBus', () => {
  it('subscribes, emits, and unsubscribes', () => {
    const bus = new EventBus();
    const fn = vi.fn();
    const unsub = bus.on('ping', fn);
    bus.emit('ping', { ok: true });
    expect(fn).toHaveBeenCalledWith({ ok: true });
    unsub();
    bus.emit('ping', { ok: false });
    expect(fn).toHaveBeenCalledTimes(1);
  });
});

describe('StateMachine', () => {
  it('enforces valid transitions', () => {
    const sm = new StateMachine();
    expect(sm.state).toBe('Boot');
    expect(sm.transition('GameOver')).toBe(false);
    expect(sm.transition('Menu')).toBe(true);
    expect(sm.transition('Play')).toBe(true);
    expect(sm.transition('Pause')).toBe(true);
    expect(sm.state).toBe('Pause');
  });
});

describe('stepAccumulator', () => {
  it('clamps large delta and runs fixed steps', () => {
    let steps = 0;
    const rem = stepAccumulator(0, 0.5, 1 / 60, 0.1, () => {
      steps += 1;
    });
    expect(steps).toBe(6);
    expect(rem).toBeGreaterThanOrEqual(0);
    expect(rem).toBeLessThan(1 / 60);
  });
});
