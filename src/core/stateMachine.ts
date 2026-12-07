export type GameState = 'Boot' | 'Menu' | 'Play' | 'Pause' | 'GameOver';

const TRANSITIONS: Record<GameState, readonly GameState[]> = {
  Boot: ['Menu', 'Play'],
  Menu: ['Play'],
  Play: ['Pause', 'GameOver', 'Menu'],
  Pause: ['Play', 'Menu'],
  GameOver: ['Menu', 'Play'],
};

export class StateMachine {
  private current: GameState = 'Boot';
  private onChangeCallbacks: Array<(next: GameState, prev: GameState) => void> = [];

  get state(): GameState {
    return this.current;
  }

  canTransition(next: GameState): boolean {
    return TRANSITIONS[this.current].includes(next);
  }

  transition(next: GameState): boolean {
    if (!this.canTransition(next)) return false;
    const prev = this.current;
    this.current = next;
    for (const cb of this.onChangeCallbacks) {
      cb(next, prev);
    }
    return true;
  }

  onChange(cb: (next: GameState, prev: GameState) => void): () => void {
    this.onChangeCallbacks.push(cb);
    return () => {
      this.onChangeCallbacks = this.onChangeCallbacks.filter((fn) => fn !== cb);
    };
  }
}
