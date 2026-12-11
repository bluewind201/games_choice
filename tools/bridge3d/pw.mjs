// Shared Playwright launcher (uses the BuildToolset Playwright + Chromium).
import { createRequire } from 'node:module';
process.env.PLAYWRIGHT_BROWSERS_PATH ||= 'D:\\BuildToolset\\ms-playwright';
const require = createRequire('D:\\BuildToolset\\web-inspect\\package.json');
export const { chromium } = require('playwright');
export const launch = () => chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--allow-file-access-from-files'] });
