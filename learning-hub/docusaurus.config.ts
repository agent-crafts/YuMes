import type {Config} from '@docusaurus/types';
const config: Config = {title:'YuMes Learning Hub',
  favicon: 'img/favicon.svg',
  headTags: [{tagName:'link',attributes:{rel:'manifest',href:(process.env.HUB_BASE_URL || '/')+'manifest.webmanifest'}}],
  clientModules:['./src/pwa.ts'],url:'http://yumes-hub.runasp.net',baseUrl:process.env.HUB_BASE_URL || '/',staticDirectories:['static','handbook'],onBrokenLinks:'throw',onBrokenMarkdownLinks:'warn',markdown:{mermaid:true},themes:['@docusaurus/theme-mermaid'],presets:[['classic',{docs:false,blog:false,theme:{customCss:'./src/css/custom.css'}}]],themeConfig:{navbar:{title:'YuMes / Learning',items:[{to:'/',label:'Explorer',position:'left'}]},colorMode:{defaultMode:'dark',respectPrefersColorScheme:true}}};export default config;
