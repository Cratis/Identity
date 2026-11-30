---
description: "Customize every screen Cratis Identity shows: logo, custom CSS, and replaceable HTML templates with placeholders, the same model as Cratis Ante and AuthProxy."
---

# Customize screens

Identity renders a handful of screens to a person: consent, device verification, sign-out and refusals. They share one built-in shell and one stylesheet, and you can restyle or replace them without rebuilding the image. The model matches [Ante](https://github.com/Cratis/Ante) (`LogoUrl`, `CustomCssUrl`) and [AuthProxy](https://github.com/Cratis/AuthProxy) (a directory of replaceable pages with `styles.css` and `logo.svg`), so a deployment can make all three look alike.

Identity has no sign-in or provider-selection screen of its own: sign-in is a redirect to the upstream provider, and a failed return shows the `error` screen. Protocol errors that go back to a client's redirect URI are not pages.

## Options

All keys are under `Identity:Pages` (environment variables use `Identity__Pages__...`). Every value is optional.

| Key | Default | Meaning |
| --- | --- | --- |
| `LogoUrl` | empty | Logo on every screen. A same-origin path (`/branding/logo.svg`) or an `https` URL. Empty uses `logo.svg` from `Path` if present, otherwise the text wordmark. |
| `CustomCssUrl` | empty | Stylesheet linked **after** the built-in one. A same-origin path or an `https` URL. |
| `Path` | empty | Directory of replaceable templates and assets (below). Must exist at startup. |

A malformed URL, a non-`https` cross-origin URL (including `http:`, `//host` and `javascript:`) or a missing `Path` fails startup. The logo and CSS origins are added to the screens' `img-src` and `style-src`; scripts and inline styles stay blocked.

```yaml
services:
  identity:
    image: cratis/identity
    volumes:
      - ./identity-pages:/mnt/pages:ro
    environment:
      Identity__Pages__Path: /mnt/pages
      Identity__Pages__CustomCssUrl: /branding/lobby.css
```

## Screens and template files

Put a file named `{screen}.html` in `Path` to replace that screen. A missing file uses the built-in template.

| File | Shown when | Extra placeholders |
| --- | --- | --- |
| `consent.html` | A client asks for access to a resource | `clientName`, `clientId`, `redirect` |
| `identity-consent.html` | A client asks for sign-in only | `clientName`, `redirect` |
| `device-entry.html` | Manual device code entry | `issuer` |
| `device-review.html` | Reviewing a device request | `issuer`, `clientName`, `clientId`, `login` |
| `device-unavailable.html` | Invalid or expired device code (400) | none |
| `device-throttled.html` | Too many device code attempts (429) | none |
| `device-complete.html` | Device verification finished | none |
| `end-session.html` | Confirming a logout request | `message`, `action` |
| `sign-out.html` | The standalone sign-out form | `action` |
| `signed-out.html` | The session has ended | none |
| `error.html` | A refused request: expired form, invalid logout hint, failed upstream sign-in (400) | `message` |

## Placeholders

`{{name}}` inserts a plain-text value **HTML-encoded**, in text and in attributes. `{{{name}}}` inserts trusted markup unchanged and is available only for the names below. Unknown names render empty, and inserted values are never scanned for placeholders again.

| Placeholder | Kind | Value |
| --- | --- | --- |
| `{{{content}}}` | markup | The built-in body of the screen: the heading, text, and the functional form with its antiforgery token and hidden fields. Include it so the screen still works. |
| `{{{head}}}` | markup | The stylesheet `link` elements (built-in, then `CustomCssUrl`). Put it in `<head>`. |
| `{{{logo}}}` | markup | The logo `img`, or the wordmark. |
| `{{title}}`, `{{screen}}` | text | The page title and the screen name. |
| `{{logoUrl}}`, `{{stylesUrl}}`, `{{customCssUrl}}` | text | The asset addresses, for use in your own markup. |

Request-derived values (client name, login, messages) reach a template only as encoded text or inside `{{{content}}}`, which Identity has already encoded. Do not rely on inline scripts or styles in a template: the content security policy blocks them. Use `styles.css` or `CustomCssUrl`.

```html
<!DOCTYPE html>
<html lang="en">
<head><meta charset="utf-8"><title>{{title}}</title>{{{head}}}</head>
<body class="acme identity-screen-{{screen}}">
  <header>{{{logo}}}</header>
  <main>
    <p>Signing in to Acme as part of <strong>{{clientName}}</strong>.</p>
    {{{content}}}
  </main>
</body>
</html>
```

## Styles and logo

The built-in `styles.css` and the default templates use the same hooks you can target from `CustomCssUrl`:

- Custom properties on `:root`: `--identity-background`, `--identity-foreground`, `--identity-card-background`, `--identity-border`, `--identity-accent`, `--identity-accent-foreground`, `--identity-warning-background`, `--identity-error`, `--identity-font`, `--identity-logo-height`.
- Classes: `identity-page`, `identity-screen-{screen}` (on `body`), `identity-card`, `identity-brand`, `identity-logo`, `identity-wordmark`, `identity-warning`, `identity-error`, `identity-button`, `identity-button-primary`.

A `styles.css` in `Path` replaces the built-in stylesheet entirely; `CustomCssUrl` is applied on top of whichever is in use. A `logo.svg` in `Path` is used when `LogoUrl` is empty.

## How assets are served

Identity serves the stylesheet and logo from `{RoutePrefix}/pages/{version}/{file}`. Only `styles.css` and `logo.svg` are ever resolved; any other name (including path segments, encoded separators and template names) returns `404`, so nothing else in `Path` is readable. `{version}` is a content hash: a request with the current version gets `Cache-Control: public, max-age=31536000, immutable`, a stale one `no-cache`, and every response carries an `ETag`. Edits to files in `Path` are picked up without a restart; the page links change with the hash. Screens themselves are `Cache-Control: no-store`.
