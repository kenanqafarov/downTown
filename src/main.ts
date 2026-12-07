import { GameLoop } from './core/gameLoop.ts';
import { StateMachine } from './core/stateMachine.ts';
import { ScaffoldScene } from './scenes/scaffoldScene.ts';
import { DebugOverlay } from './ui/debugOverlay.ts';

const app = document.getElementById('app');
if (!app) {
  throw new Error('Root #app element not found');
}

const stateMachine = new StateMachine();
const scaffoldScene = new ScaffoldScene(app);
const debugOverlay = new DebugOverlay(app, true);

stateMachine.transition('Play');

const loop = new GameLoop({
  fixedUpdate: (dt) => {
    scaffoldScene.update(dt);
  },
  render: (_alpha, frameDelta) => {
    scaffoldScene.render();
    debugOverlay.update(frameDelta, scaffoldScene.renderer);
  },
});

loop.start();

window.addEventListener('beforeunload', () => {
  loop.stop();
  debugOverlay.dispose();
  scaffoldScene.dispose();
});
