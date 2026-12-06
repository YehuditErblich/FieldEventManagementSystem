---
name: styling
description: Styling rules for the Angular client - plain SCSS design system in a separate styles folder, gentle classic look, design tokens, no UI library, RTL-ready. Use when writing any .scss, global style, or component markup that needs styling.
---

# Styling

## No external library
Plain SCSS only. No Angular Material, Bootstrap, Tailwind, PrimeNG, or icon/CSS frameworks.

## Separate styles folder
```
src/Client/src/styles/
  _tokens.scss       CSS custom properties: colors, spacing, typography, radius, shadow
  _base.scss         reset, font, headings, links, focus
  _layout.scss       page shell, header, main content, grid helpers
  _components.scss   buttons, form fields, tables, cards, alerts
src/Client/src/styles.scss   imports the four files above, in this order
```

## Look: gentle and classic
- Off-white background, dark gray text, one restrained accent (navy blue).
- Thin borders, slightly rounded corners, a very soft shadow.
- Readable system font stack, generous spacing.
- No flashy animations; only short, subtle transitions on hover/focus.

```scss
:root {
  --color-bg: #fafaf8;
  --color-surface: #ffffff;
  --color-text: #2b2b2b;
  --color-muted: #6b6b6b;
  --color-border: #dcdcd7;
  --color-accent: #1f3a5f;
  --color-danger: #9b2c2c;
  --color-success: #2f6b3a;

  --space-1: 0.25rem;
  --space-2: 0.5rem;
  --space-3: 1rem;
  --space-4: 1.5rem;
  --space-5: 2rem;

  --font-family: system-ui, "Segoe UI", Arial, sans-serif;
  --font-size-base: 1rem;
  --radius: 4px;
  --shadow: 0 1px 2px rgb(0 0 0 / 6%);
}
```

## Rules
- Every design value comes from a token. No hardcoded colors or sizes in components.
- A component `.scss` holds only layout unique to that component. Buttons, fields, tables, and cards use the global classes (`.btn`, `.btn-primary`, `.field`, `.table`, `.card`, `.alert`).
- A style needed in two components moves to `_components.scss` - never copied.
- Logical CSS properties (`margin-inline`, `padding-inline-start`, `inset-inline`) so the UI works right-to-left in Hebrew.
- Accessibility: sufficient contrast (WCAG AA) and a clearly visible `:focus-visible` outline.
