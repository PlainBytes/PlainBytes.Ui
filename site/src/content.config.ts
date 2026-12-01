import { defineCollection } from 'astro:content';
import { glob } from 'astro/loaders';

/** The folder name is the id: `components/SplitView/README.md` → `SplitView`; `rules/apps.md` → `apps`. */
const byFolder = ({ entry }: { entry: string }) => entry.split('/')[0];
const byFile = ({ entry }: { entry: string }) => entry.replace(/\.md$/, '');

export const collections = {
  components: defineCollection({ loader: glob({ pattern: '*/README.md', base: '../components', generateId: byFolder }) }),
  rules: defineCollection({ loader: glob({ pattern: '*.md', base: '../rules', generateId: byFile }) }),
};
