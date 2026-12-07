import type { EventBus } from '../core/events.ts';

export class AudioSystem {
  private ctx: AudioContext | null = null;
  private droneOsc: OscillatorNode | null = null;
  private droneGain: GainNode | null = null;
  private scrapeCooldown = 0;
  private stepTimer = 0;
  private unsubs: Array<() => void> = [];

  attach(events: EventBus): void {
    this.unsubs.push(
      events.on('flashlight:toggle', () => this.playClick()),
      events.on('key:collected', () => this.playPickup()),
      events.on('player:damaged', () => this.playHit()),
      events.on('game:win', () => this.playSting(true)),
      events.on('game:lose', () => this.playSting(false)),
      events.on<{ isMoving: boolean }>('player:tick', (p) => {
        if (p?.isMoving) {
          this.stepTimer += 1 / 60;
          if (this.stepTimer >= 0.38) {
            this.stepTimer = 0;
            this.playFootstep();
          }
        } else {
          this.stepTimer = 0.25;
        }
      }),
      events.on<{ anyMoving: boolean }>('enemies:state', (s) => {
        if (s?.anyMoving && this.scrapeCooldown <= 0) {
          this.scrapeCooldown = 0.75;
          this.playScrape();
        }
      }),
    );
  }

  unlock(): void {
    if (!this.ctx) {
      const AudioCtx =
        window.AudioContext ||
        (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
      if (!AudioCtx) return;
      this.ctx = new AudioCtx();
      this.startDrone();
    }
    if (this.ctx.state === 'suspended') {
      void this.ctx.resume();
    }
  }

  update(dt: number): void {
    if (this.scrapeCooldown > 0) {
      this.scrapeCooldown = Math.max(0, this.scrapeCooldown - dt);
    }
  }

  private startDrone(): void {
    if (!this.ctx || this.droneOsc) return;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = 'sawtooth';
    osc.frequency.value = 46;

    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.value = 140;

    gain.gain.value = 0.04;
    osc.connect(filter);
    filter.connect(gain);
    gain.connect(this.ctx.destination);
    osc.start();
    this.droneOsc = osc;
    this.droneGain = gain;
  }

  private playTone(freq: number, duration: number, type: OscillatorType, volume: number): void {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(freq, now);
    gain.gain.setValueAtTime(volume, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + duration);
    osc.connect(gain);
    gain.connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + duration);
  }

  private playClick(): void {
    this.playTone(900, 0.04, 'square', 0.08);
  }

  private playFootstep(): void {
    this.playTone(95, 0.08, 'triangle', 0.06);
  }

  private playScrape(): void {
    this.playTone(130, 0.18, 'sawtooth', 0.035);
  }

  private playPickup(): void {
    this.playTone(620, 0.15, 'sine', 0.1);
  }

  private playHit(): void {
    this.playTone(70, 0.3, 'sawtooth', 0.18);
  }

  private playSting(win: boolean): void {
    this.playTone(win ? 520 : 58, 0.55, win ? 'triangle' : 'sawtooth', 0.15);
  }

  dispose(): void {
    for (const unsub of this.unsubs) unsub();
    this.unsubs = [];
    this.droneOsc?.stop();
    this.droneOsc?.disconnect();
    this.droneGain?.disconnect();
    void this.ctx?.close();
    this.ctx = null;
  }
}
