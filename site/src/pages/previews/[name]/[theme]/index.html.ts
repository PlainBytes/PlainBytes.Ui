import type { APIRoute, GetStaticPaths } from 'astro';
import { entries } from '../../../../lib/catalogue.ts';
import { previewDocument, type Theme } from '../../../../lib/preview.ts';
import { href } from '../../../../lib/url.ts';

export const getStaticPaths = (() =>
  entries.flatMap((e) => (['light', 'dark'] as const).map((theme) => ({ params: { name: e.name, theme }, props: { html: e.html } })))) satisfies GetStaticPaths;

export const GET: APIRoute = ({ params, props }) => {
  const css = ['fonts.css', 'tokens.css', 'components.css'].map((f) => href(`ui/dist/${f}`));
  const body = previewDocument((props as { html: string }).html, params.theme as Theme, css, href('ui/assets/'));
  return new Response(body, { headers: { 'Content-Type': 'text/html; charset=utf-8' } });
};
