// Hands the microphone's sound to the listener in tenth-of-a-second pieces.
registerProcessor('tap', class extends AudioWorkletProcessor {
  constructor() { super(); this.b = new Float32Array(1600); this.n = 0; this.port.onmessage = e => { this.out = e.data; }; }
  process(inputs) {
    const c = inputs[0][0]; if (!c || !this.out) return true;
    for (let i = 0; i < c.length; i++) { this.b[this.n++] = c[i]; if (this.n === 1600) { this.out.postMessage(this.b, [this.b.buffer]); this.b = new Float32Array(1600); this.n = 0; } }
    return true;
  }
});
