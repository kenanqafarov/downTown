import { AssetLoader } from './core/assetLoader.ts';
import { CONFIG } from './core/config.ts';
import { EventBus } from './core/events.ts';
import { GameLoop } from './core/gameLoop.ts';
import { InputManager } from './core/input.ts';
import { StateMachine } from './core/stateMachine.ts';
import { GameScene } from './scenes/gameScene.ts';
import { AudioSystem } from './systems/audioSystem.ts';
import { DebugOverlay } from './ui/debugOverlay.ts';
import { HudOverlay } from './ui/hud.ts';
import { MenuOverlay } from './ui/menus.ts';

const app = document.getElementById('app');
if (!app) {
  throw new Error('Root #app element not found');
}

const events = new EventBus();
const stateMachine = new StateMachine();
const input = new InputManager();
const assetLoader = new AssetLoader();
const audio = new AudioSystem();
const gameScene = new GameScene(app, events, assetLoader);

const showDebug = new URLSearchParams(window.location.search).has(CONFIG.debugParam);
const debugOverlay = new DebugOverlay(app, showDebug);
const hud = new HudOverlay(app, events);

let lastWinOutcome: boolean | null = null;

const menu = new MenuOverlay(app, () => {
  audio.unlock();
  if (stateMachine.state === 'GameOver') {
    gameScene.resetRun();
  }
  if (stateMachine.transition('Play')) {
    const lockResult = gameScene.renderer.domElement.requestPointerLock?.() as
      Promise<void> | undefined;
    void Promise.resolve(lockResult).catch(() => {
      // Pointer lock may be rejected in headless or iframe contexts
    });
  }
});

input.attach(gameScene.renderer.domElement);
audio.attach(events);

stateMachine.onChange((next) => {
  hud.setVisible(next === 'Play');
  menu.syncState(next, lastWinOutcome);
});

events.on('game:win', () => {
  lastWinOutcome = true;
  document.exitPointerLock?.();
  stateMachine.transition('GameOver');
});

events.on('game:lose', () => {
  lastWinOutcome = false;
  document.exitPointerLock?.();
  stateMachine.transition('GameOver');
});

document.addEventListener('pointerlockchange', () => {
  if (
    document.pointerLockElement !== gameScene.renderer.domElement &&
    stateMachine.state === 'Play'
  ) {
    stateMachine.transition('Pause');
  }
});

window.addEventListener('keydown', (e) => {
  if (e.code === 'F3') {
    e.preventDefault();
    debugOverlay.toggle();
  }
});

const loop = new GameLoop({
  fixedUpdate: (dt) => {
    audio.update(dt);
    if (stateMachine.state === 'Play') {
      gameScene.update(dt, input);
    }
  },
  render: (_alpha, frameDelta) => {
    gameScene.render();
    debugOverlay.update(frameDelta, gameScene.renderer);
  },
});

void gameScene.initEntities().then(() => {
  stateMachine.transition('Menu');
  loop.start();
});

window.addEventListener('beforeunload', () => {
  loop.stop();
  input.detach();
  audio.dispose();
  hud.dispose();
  menu.dispose();
  debugOverlay.dispose();
  gameScene.dispose();
});
