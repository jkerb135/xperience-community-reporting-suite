import { test } from "node:test";
import assert from "node:assert/strict";
import { createElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { TileDescription } from "./TileDescription.ts";

// Bug: a description an editor typed runs as HTML in every viewer's browser.
test("a description with HTML shows as plain text", () => {
  const html = renderToStaticMarkup(createElement(TileDescription, { id: "d", text: "<img src=x onerror=alert(1)>" }));
  assert.ok(html.includes("&lt;img src=x onerror=alert(1)&gt;</p>"));
  assert.ok(!html.includes("<img"));
});
