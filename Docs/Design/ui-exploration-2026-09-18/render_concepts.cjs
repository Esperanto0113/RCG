const {chromium} = require('/Users/tung/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright');
const path = require('path');
(async () => {
  const browser = await chromium.launch({executablePath:'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',headless:true});
  const page = await browser.newPage({viewport:{width:1600,height:1000},deviceScaleFactor:1});
  await page.goto('file://' + path.join(__dirname,'rcg-open-playfield.html'));
  await page.locator('img').evaluateAll(imgs=>Promise.all(imgs.map(i=>i.decode().catch(()=>{}))));
  for (const id of ['overview-open','cozy-open','pop-open','pixel-open','night-open','menu-open']) {
    await page.locator('#'+id).screenshot({path:path.join(__dirname,id+'.png')});
  }
  const checks = await page.locator('.phone').evaluateAll(els=>els.map(e=>({screen:e.className,height:e.clientHeight,content:e.scrollHeight,playRatio:(e.querySelector('.playfield').getBoundingClientRect().height/e.getBoundingClientRect().height).toFixed(3),panelHeight:e.querySelector('.control-pane').clientHeight,panelContent:e.querySelector('.control-pane').scrollHeight,bottomTabs:[...e.querySelectorAll('.navitem b')].map(x=>x.textContent),brokenImages:[...e.querySelectorAll('img')].filter(i=>!i.complete||!i.naturalWidth).length})));
  console.log(JSON.stringify(checks,null,2));
  require('fs').writeFileSync(path.join(__dirname,'layout-checks.json'),JSON.stringify(checks,null,2));
  await browser.close();
})().catch(e=>{console.error(e);process.exit(1)});
