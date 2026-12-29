# HTML Report Format

The fun audit is rendered as a single self-contained HTML file in the OS temp directory. Tailwind and Mermaid both come from CDNs. Mermaid handles loop and playstyle flow. Hand-built divs and inline SVG handle indicator boards, playstyle cards, and before/after decisions. Mix the two: don't lean on Mermaid for everything, it'll start to look generic.

## Scaffold

```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="utf-8" />
    <title>Find the fun: {{target name}}</title>
    <script src="https://cdn.tailwindcss.com"></script>
    <script type="module">
      import mermaid from "https://cdn.jsdelivr.net/npm/mermaid@11/dist/mermaid.esm.min.mjs";
      mermaid.initialize({ startOnLoad: true, theme: "neutral", securityLevel: "loose" });
    </script>
    <style>
      .blocked { stroke: #dc2626; }
      .weak { stroke: #d97706; }
      .present { stroke: #059669; }
    </style>
  </head>
  <body class="bg-stone-50 text-slate-900 font-sans">
    <main class="max-w-5xl mx-auto px-6 py-12 space-y-12">
      <header>...</header>
      <section id="loop">...</section>
      <section id="indicators">...</section>
      <section id="playstyles">...</section>
      <section id="findings" class="space-y-10">...</section>
      <section id="experiments">...</section>
      <section id="top-recommendation">...</section>
      <section id="not-inspected">...</section>
    </main>
  </body>
</html>
```

## Header

Target name, date, evidence inspected, and a compact legend:

- solid arrow = intended loop
- dashed arrow = actual rewarded path
- red = blocked or dominant
- amber = weak
- emerald = present

No introduction paragraph. Straight into the loop.

## Loop section

Show the shortest complete loop as a Mermaid flowchart. If intended and played loops differ, show both side by side.

```html
<div class="grid gap-4 md:grid-cols-2">
  <div class="rounded-lg border border-slate-200 bg-white p-4">
    <p class="text-xs uppercase tracking-wider text-slate-500">Intended loop</p>
    <pre class="mermaid">
      flowchart LR
        A[Read threat] --> B[Choose position]
        B --> C[Commit action]
        C --> D[See consequence]
        D --> A
    </pre>
  </div>
  <div class="rounded-lg border border-slate-200 bg-white p-4">
    <p class="text-xs uppercase tracking-wider text-slate-500">Played loop</p>
    <pre class="mermaid">
      flowchart LR
        A[See target] --> B[Repeat safest action]
        B --> C[Win]
        classDef leak stroke:#dc2626,stroke-width:2px;
        class B leak
    </pre>
  </div>
</div>
```

Under the diagrams: one sentence for the intended experience, one sentence for what the player actually spends time doing.

## Indicator board

Eight compact tiles: readable loop, agency, stakes, tension, mastery, fair surprise, repeat pull, identity. Each tile gets a badge: `Present`, `Weak`, or `Blocked`. One evidence line under the badge. No paragraphs.

```html
<div class="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
  <article class="rounded-lg border border-slate-200 bg-white p-4">
    <p class="text-xs uppercase tracking-wider text-slate-500">Agency</p>
    <span class="mt-2 inline-block rounded-full bg-amber-100 px-2 py-0.5 text-xs text-amber-800">Weak</span>
    <p class="mt-2 text-sm text-slate-600">Two actions exist; one wins every time.</p>
  </article>
</div>
```

## Playstyle cards

Seven cards in a grid. Each card:

- **Title:** the playstyle
- **Does:** one line
- **Rewarded with:** one line
- **Intended decisions remain?** `Yes`, `Partial`, or `No`

If turtle, optimizer, and skipper all show `No`, mark that as the top finding.

```html
<article class="rounded-lg border border-slate-200 bg-white p-4">
  <h3 class="font-serif text-lg">Turtle</h3>
  <p class="mt-2 text-sm"><span class="text-xs uppercase tracking-wider text-slate-500">Does</span> Always takes the safest legal action.</p>
  <p class="mt-1 text-sm"><span class="text-xs uppercase tracking-wider text-slate-500">Rewarded with</span> A win, with no lost resources.</p>
  <p class="mt-2 text-sm">Intended decisions remain? <strong>No</strong></p>
</article>
```

## Finding card

Each serious barrier or collapsed decision is one `<article>`:

- **Title:** short, names the break (e.g. "Safest action is also the winning action")
- **Badge:** `Blocking` = red, `Weakening` = amber, `Watch` = slate
- **Evidence:** monospaced list of files, rules, numbers, or observed beats
- **Before / After diagram:** current rewarded play vs the decision the loop is supposed to force
- **Problem:** one sentence
- **Hypothesis:** one sentence
- **Playtest:** one pass/fail a human could see

No paragraphs of explanation. If the diagram needs a paragraph, redraw the diagram.

```html
<article id="finding-safe-optimal" class="rounded-xl border border-slate-200 bg-white p-6 space-y-4">
  <div class="flex items-center gap-2">
    <h2 class="font-serif text-2xl">Safest action is also the winning action</h2>
    <span class="rounded-full bg-red-100 px-2 py-0.5 text-xs text-red-800">Blocking</span>
  </div>
  <ul class="font-mono text-sm text-slate-600">
    <li>rules: safest action has the highest expected payoff</li>
  </ul>
  <div class="grid gap-4 md:grid-cols-2">
    <div class="rounded-lg border border-slate-200 p-4">
      <p class="text-xs uppercase tracking-wider text-slate-500">Played</p>
      <!-- current rewarded path -->
    </div>
    <div class="rounded-lg border border-slate-200 p-4">
      <p class="text-xs uppercase tracking-wider text-slate-500">Intended decision</p>
      <!-- the choice the loop is supposed to force -->
    </div>
  </div>
  <p><strong>Problem:</strong> The turtle never has to take a risk.</p>
  <p><strong>Hypothesis:</strong> A cost on the safe action would restore the intended choice.</p>
  <p><strong>Playtest:</strong> After the change, a turtle should lose more often than a player who takes the intended risk.</p>
</article>
```

## Diagram patterns

Pick the pattern that fits the finding. Mix them. Don't make every diagram look the same.

### Mermaid loop (the workhorse for verb → decision → consequence)

Use a Mermaid `flowchart` when the point is the cycle itself, or when intended and played loops diverge. Wrap it in a Tailwind-styled card. Colour the dominant or leaked step red.

### Before / after decision

Two columns. Left: what the player actually does. Right: the choice the loop is supposed to force. Hand-built boxes work well when Mermaid's layout fights a short decision tree.

### Playstyle collapse

Show turtle, optimizer, and skipper as three paths that converge on the same rewarded action. If they converge, the intended decisions are gone.

## Experiments section

One cut, then three experiment cards. Each experiment card:

- the variable to change
- the hypothesis
- the pass/fail
- a time box if it can be tried quickly

## Top recommendation

One larger card. The smallest playtest that would confirm or kill the main finding. Anchor link to the finding card. That's it.

## Not inspected

A short list at the end. If the audit only had a design doc, say so here.

## Style guidance

- Lean editorial, not corporate-dashboard. Generous whitespace. Serif optional for headings (`font-serif` works well with stone/slate).
- Colour sparingly: emerald for present, amber for weak, red for blocked or dominant.
- Keep diagrams ~320px tall so before/after sits side by side without scrolling.
- Use `text-xs uppercase tracking-wider` for schematic labels, so they read as schematic, not as UI.
- The only scripts are the Tailwind CDN and the Mermaid ESM import. The report is otherwise static: no app code, no interactivity beyond Mermaid's own rendering.

## Tone

Plain English, concise. Use the audit vocabulary exactly.

**Use:** indicator, barrier, intended loop, played loop, playstyle, decision, evidence, hypothesis, playtest.

**Never substitute:** fun score, juice pass, "this is fun," "has potential," "could be engaging."

**Phrasings that fit the style:**

- "Played loop skips the intended decision."
- "Turtle and optimizer succeed the same way."
- "Agency is weak: two actions exist; one wins every time."
- "Playtest: after the change, the safe action should lose more often."

No hedging, no throat-clearing, no "it's worth noting that…". If a sentence could be a bullet, make it a bullet. If a bullet could be cut, cut it. If a claim is untested, mark it untested.
