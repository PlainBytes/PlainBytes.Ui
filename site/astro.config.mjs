// @ts-check
import { defineConfig } from 'astro/config';

export default defineConfig({
  site: process.env.SITE,
  base: process.env.BASE ?? '/',
  outDir: process.env.OUT_DIR ?? './dist',
  trailingSlash: 'always',
  build: { format: 'directory' },
  // README code blocks use the catalogue's own code style: Shiki's theme colours fail contrast in the light theme.
  markdown: { syntaxHighlight: false },
  vite: { server: { fs: { allow: ['..'] } } },
});
