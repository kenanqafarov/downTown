import { describe, expect, it, vi } from 'vitest';
import * as THREE from 'three';
import { EventBus } from '../src/core/events.ts';
import { CollectibleKey, ExitZone } from '../src/entities/worldProps.ts';

describe('Progression — Keys and ExitZone', () => {
  it('collects key when player enters pickup radius', () => {
    const key = new CollectibleKey(new THREE.Group(), 4, 4);
    expect(key.update(0.016, new THREE.Vector3(10, 0, 10))).toBe(false);
    expect(key.collected).toBe(false);

    expect(key.update(0.016, new THREE.Vector3(4.2, 0, 4.1))).toBe(true);
    expect(key.collected).toBe(true);
  });

  it('emits game:win only when unlocked and player reaches exit', () => {
    const bus = new EventBus();
    const onWin = vi.fn();
    bus.on('game:win', onWin);

    const setUnlocked = vi.fn();
    const exit = new ExitZone({ group: new THREE.Group(), setUnlocked }, 0, -20);

    expect(exit.checkWin(new THREE.Vector3(0, 0, -20), bus)).toBe(false);
    exit.unlock();
    expect(setUnlocked).toHaveBeenCalledWith(true);
    expect(exit.checkWin(new THREE.Vector3(0, 0, -19.5), bus)).toBe(true);
    expect(onWin).toHaveBeenCalledTimes(1);
  });
});
