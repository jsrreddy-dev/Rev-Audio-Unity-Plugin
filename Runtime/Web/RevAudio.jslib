mergeInto(LibraryManager.library, {
  $RevAudioState: { ctx: null, node: null, pushed: 0, played: 0, missed: 0 },

  RevAudio_Start__deps: ['$RevAudioState'],
  RevAudio_Start: function () {
    var S = RevAudioState;
    if (S.ctx) return S.ctx.sampleRate;
    var Context = window.AudioContext || window.webkitAudioContext;
    if (!Context) return 0;
    var ctx = S.ctx = new Context({ latencyHint: 'interactive' });
    var processor = function () {
      registerProcessor('rev-audio', class extends AudioWorkletProcessor {
        constructor() {
          super();
          this.queue = []; this.at = 0; this.ready = 0; this.played = 0; this.missed = 0; this.gain = 0; this.open = false; this.blocks = 0;
          this.port.onmessage = (e) => { this.queue.push(e.data); this.ready += e.data.length / 2; };
        }
        process(inputs, outputs) {
          const L = outputs[0][0], R = outputs[0][1] || L;
          // Fade out just before running dry and back in once refilled, so a freeze is a dip and not a click.
          if (this.ready < 512) this.open = false; else if (this.ready > 1536) this.open = true;
          const to = this.open ? 1 : 0;
          for (let i = 0; i < L.length; i++) {
            this.gain += Math.max(-0.004, Math.min(0.004, to - this.gain));
            if (!this.queue.length || (!this.open && this.gain <= 0)) { L[i] = R[i] = 0; this.missed++; continue; }
            const b = this.queue[0];
            L[i] = b[this.at] * this.gain; R[i] = b[this.at + 1] * this.gain;
            this.at += 2; this.played++; this.ready--;
            if (this.at >= b.length) { this.queue.shift(); this.at = 0; }
          }
          if (++this.blocks % 4 === 0) this.port.postMessage([this.played, this.missed]);
          return true;
        }
      });
    };
    var url = URL.createObjectURL(new Blob(['(' + processor.toString() + ')()'], { type: 'application/javascript' }));
    if (!ctx.audioWorklet) { console.warn('Rev Audio: no sound, because this page is not served over https.'); return ctx.sampleRate; }
    ctx.audioWorklet.addModule(url).then(function () {
      URL.revokeObjectURL(url);
      var node = new AudioWorkletNode(ctx, 'rev-audio', { numberOfInputs: 0, outputChannelCount: [2] });
      node.port.onmessage = function (e) { S.played = e.data[0]; S.missed = e.data[1]; };
      node.connect(ctx.destination);
      S.node = node;
    }).catch(function (e) { console.warn('Rev Audio: the browser refused to start sound.', e); });
    // Browsers only allow sound after a click, tap or key. Kept for good: phones can suspend sound again after a call.
    var wake = function () { if (ctx.state !== 'running') ctx.resume(); };
    ['pointerdown', 'pointerup', 'touchend', 'keydown'].forEach(function (n) { window.addEventListener(n, wake, true); });
    window.revAudio = S; // for looking at from the browser console
    return ctx.sampleRate;
  },

  // Frames waiting to be heard, or -1 while the browser won't play yet.
  // Also -1 in a hidden tab: browsers slow it to about one frame a second, which would stutter. Quiet is better.
  RevAudio_Waiting__deps: ['$RevAudioState'],
  RevAudio_Waiting: function () {
    var S = RevAudioState;
    return S.node && S.ctx.state === 'running' && !document.hidden ? S.pushed - S.played : -1;
  },

  RevAudio_Push__deps: ['$RevAudioState'],
  RevAudio_Push: function (pointer, frames) {
    var S = RevAudioState, block = HEAPF32.slice(pointer >>> 2, (pointer >>> 2) + frames * 2);
    S.node.port.postMessage(block, [block.buffer]);
    S.pushed += frames;
  }
});
