// The instrument plate: one small diagram per lesson, chosen by the manifest's "viz" key.
// Animation is CSS-only, so prefers-reduced-motion switches it off (see motionlab.css).
"use strict";

const Viz = (() => {
  const NS = "http://www.w3.org/2000/svg";
  const W = 600, H = 340;

  function s(tag, attrs = {}, text) {
    const n = document.createElementNS(NS, tag);
    for (const [k, v] of Object.entries(attrs)) n.setAttribute(k, v);
    if (text !== undefined) n.textContent = text;
    return n;
  }

  function arrow(g, x1, y1, x2, y2, cls = "viz-arrow", head = "viz-arrowhead") {
    g.append(s("line", { x1, y1, x2, y2, class: cls }));
    const a = Math.atan2(y2 - y1, x2 - x1), L = 13, Wd = 7;
    const p = (dx, dy) => `${x2 - L * Math.cos(a) + dy * Math.sin(a)},${y2 - L * Math.sin(a) - dy * Math.cos(a)}`;
    g.append(s("polygon", { points: `${x2},${y2} ${p(0, Wd)} ${p(0, -Wd)}`, class: head }));
  }

  function axes(g, xLabel, yLabel) {
    const ox = 70, oy = 290;
    arrow(g, ox, oy, 560, oy, "viz-axis", "viz-arrowhead");
    arrow(g, ox, oy, ox, 30, "viz-axis", "viz-arrowhead");
    g.append(s("text", { x: 560, y: oy + 26, class: "viz-label", "text-anchor": "end" }, xLabel));
    g.append(s("text", { x: ox - 12, y: 40, class: "viz-label", "text-anchor": "end" }, yLabel));
    g.append(s("text", { x: ox - 10, y: oy + 18, class: "viz-label", "text-anchor": "end" }, "0"));
    return { ox, oy };
  }

  function seq(node, i, n) {
    node.classList.add("viz-seq");
    node.style.animationDelay = `${(i / n) * 4}s`;
    return node;
  }

  // positions: x coordinates of the object at equal time steps
  function trail(g, positions, y, label) {
    g.append(s("line", { x1: 50, y1: y + 22, x2: 560, y2: y + 22, class: "viz-tick" }));
    positions.forEach((x, i) => {
      g.append(s("line", { x1: x, y1: y + 16, x2: x, y2: y + 28, class: "viz-tick" }));
      g.append(seq(s("circle", { cx: x, cy: y, r: 9, class: "viz-trail" }), i, positions.length));
      g.append(s("text", { x, y: y + 46, class: "viz-label", "text-anchor": "middle" }, `t=${i}`));
    });
    if (label) g.append(s("text", { x: 50, y: y - 22, class: "viz-note" }, label));
  }

  const DRAW = {
    numberline(g) {
      const y = 190, x0 = 300, step = 46;
      arrow(g, 40, y, 572, y, "viz-axis", "viz-arrowhead");
      g.append(s("line", { x1: 40, y1: y, x2: 30, y2: y, class: "viz-axis" }));
      for (let k = -5; k <= 5; k++) {
        const x = x0 + k * step;
        g.append(s("line", { x1: x, y1: y - (k === 0 ? 14 : 8), x2: x, y2: y + (k === 0 ? 14 : 8), class: "viz-tick" }));
        g.append(s("text", { x, y: y + 34, class: k === 0 ? "viz-label-strong" : "viz-label", "text-anchor": "middle" }, k > 0 ? `+${k}` : `${k}`));
      }
      g.append(s("circle", { cx: x0, cy: y, r: 9, class: "viz-origin" }));
      g.append(s("text", { x: x0, y: y - 26, class: "viz-label-strong", "text-anchor": "middle" }, "origin  x = 0"));
      arrow(g, 360, 110, 500, 110);
      g.append(s("text", { x: 430, y: 96, class: "viz-label", "text-anchor": "middle" }, "positive direction"));
      const a = s("circle", { cx: x0 + 3 * step, cy: y, r: 11, class: "viz-probe" });
      g.append(a, s("text", { x: x0 + 3 * step, y: y + 62, class: "viz-label-strong", "text-anchor": "middle" }, "x = +3"));
      const b = s("circle", { cx: x0 - 2 * step, cy: y, r: 11, class: "viz-probe" });
      g.append(b, s("text", { x: x0 - 2 * step, y: y + 62, class: "viz-label-strong", "text-anchor": "middle" }, "x = −2"));
      seq(a, 0, 2); seq(b, 1, 2);
    },
    displacement(g) {
      g.append(s("path", { d: "M90 250 C 150 40, 300 40, 330 170 S 470 300, 510 120", class: "viz-path" }));
      arrow(g, 90, 250, 498, 126);
      g.append(s("circle", { cx: 90, cy: 250, r: 9, class: "viz-origin" }));
      g.append(s("circle", { cx: 510, cy: 120, r: 9, class: "viz-trail" }));
      g.append(s("text", { x: 72, y: 280, class: "viz-label-strong" }, "start"));
      g.append(s("text", { x: 520, y: 112, class: "viz-label-strong" }, "finish"));
      g.append(s("text", { x: 200, y: 70, class: "viz-note" }, "distance: the path walked"));
      g.append(s("text", { x: 300, y: 228, class: "viz-note" }, "displacement: start → finish"));
    },
    frames(g) {
      g.append(s("rect", { x: 120, y: 40, width: 140, height: 270, class: "viz-box" }));
      for (let i = 0; i < 6; i++) g.append(s("line", { x1: 120, y1: 70 + i * 42, x2: 104, y2: 70 + i * 42, class: "viz-tick" }));
      const cab = s("g", { class: "viz-rise" });
      cab.append(s("rect", { x: 140, y: 220, width: 100, height: 80, class: "viz-box" }));
      cab.append(s("circle", { cx: 190, cy: 255, r: 12, class: "viz-trail" }));
      g.append(cab);
      arrow(g, 290, 290, 290, 120);
      g.append(s("text", { x: 310, y: 150, class: "viz-note" }, "cabin moves relative to the building"));
      g.append(s("text", { x: 310, y: 190, class: "viz-note" }, "rider is at rest relative to the cabin"));
      g.append(s("text", { x: 310, y: 230, class: "viz-label" }, "same rider, two frames"));
    },
    "trail-uniform"(g) { trail(g, [70, 160, 250, 340, 430, 520], 150, "equal distances in equal times"); },
    "trail-nonuniform"(g) { trail(g, [70, 100, 160, 240, 380, 530], 150, "unequal distances in equal times"); },
    "trail-speed"(g) {
      trail(g, [70, 160, 250, 340, 430, 520], 120, "distance per unit time");
      g.append(s("text", { x: 300, y: 260, class: "viz-label-strong", "text-anchor": "middle" }, "speed = distance ÷ time"));
    },
    "trail-velocity"(g) {
      trail(g, [300, 360, 420, 480, 540], 90, "moving in the + direction");
      arrow(g, 300, 210, 240, 210);
      [300, 240, 180, 120, 60].forEach((x, i) => g.append(seq(s("circle", { cx: x, cy: 250, r: 9, class: "viz-trail" }), i, 5)));
      g.append(s("text", { x: 60, y: 300, class: "viz-note" }, "same speed, opposite direction: negative velocity"));
    },
    "trail-accel"(g) {
      trail(g, [60, 92, 136, 196, 276, 380], 80, "speeding up: gaps grow");
      trail(g, [230, 334, 414, 474, 516, 548], 210, "slowing down: gaps shrink");
    },
    "graph-dt"(g) {
      const { ox, oy } = axes(g, "time", "distance");
      g.append(s("line", { x1: ox, y1: oy, x2: 520, y2: 70, class: "viz-line" }));
      g.append(s("path", { d: `M${ox} ${oy} Q 380 ${oy} 520 60`, class: "viz-line-2" }));
      g.append(s("path", { d: "M250 202 h110 v-54", class: "viz-path" }));
      g.append(s("text", { x: 372, y: 186, class: "viz-label" }, "Δd"));
      g.append(s("text", { x: 296, y: 222, class: "viz-label" }, "Δt"));
      g.append(s("text", { x: 150, y: 120, class: "viz-note" }, "slope = speed"));
    },
    "graph-vt"(g) {
      const { ox, oy } = axes(g, "time", "velocity");
      g.append(s("polygon", { points: `${ox},${oy} ${ox},210 470,90 470,${oy}`, class: "viz-area" }));
      g.append(s("line", { x1: ox, y1: 210, x2: 470, y2: 90, class: "viz-line" }));
      g.append(s("text", { x: 220, y: 250, class: "viz-note" }, "area = displacement"));
      g.append(s("text", { x: 300, y: 112, class: "viz-note" }, "slope = acceleration"));
    },
    "graph-eom"(g) {
      const { ox, oy } = axes(g, "time t", "velocity");
      g.append(s("polygon", { points: `${ox},${oy} ${ox},220 480,80 480,${oy}`, class: "viz-area" }));
      g.append(s("line", { x1: ox, y1: 220, x2: 480, y2: 80, class: "viz-line" }));
      g.append(s("text", { x: ox - 10, y: 225, class: "viz-label-strong", "text-anchor": "end" }, "u"));
      g.append(s("text", { x: 492, y: 84, class: "viz-label-strong" }, "v"));
      g.append(s("text", { x: 150, y: 130, class: "viz-label-strong" }, "v = u + at"));
      g.append(s("text", { x: 150, y: 156, class: "viz-label-strong" }, "s = ut + ½at²"));
      g.append(s("text", { x: 150, y: 182, class: "viz-label-strong" }, "v² = u² + 2as"));
    },
  };

  function draw(svg, module) {
    const desc = svg.querySelector("desc");
    svg.replaceChildren(desc);
    const g = s("g");
    (DRAW[module && module.viz] || DRAW.numberline)(g);
    svg.append(g);
    if (desc) desc.textContent = module ? `${module.label}: ${module.concept}` : "Diagram of the selected lesson.";
  }

  return { draw, W, H };
})();
