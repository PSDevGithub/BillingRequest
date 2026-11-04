import { createRequire } from 'node:module';
import fs from 'node:fs/promises';
import path from 'node:path';
import assert from 'node:assert/strict';
import { generateKeyPairSync, sign, createHash } from 'node:crypto';
const {privateKey,publicKey}=generateKeyPairSync('rsa',{modulusLength:2048});
const jwk={...publicKey.export({format:'jwk'}),kid:'test',use:'sig',alg:'RS256'};
import { createStaticClient } from '../tools/static-client.mjs';
const require = createRequire(import.meta.url);
const { chromium } = require(process.env.PLAYWRIGHT_MODULE ?? 'playwright');
const root = path.resolve(process.argv[2] ?? 'artifacts/direct-client-test/wwwroot');
const server = createStaticClient(root, '/BillingRequestTest/');
await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
const origin = `http://127.0.0.1:${server.address().port}`;
const browser = await chromium.launch({ channel: 'msedge', headless: true });
const context = await browser.newContext({ acceptDownloads: true });
const page = await context.newPage();
const calls = [], errors = [];
let logouts = 0;
page.on('response', response => { if(response.status()>=400) console.log('http',response.status(),new URL(response.url()).pathname); });
page.on('pageerror', error => errors.push(error.message));
page.on('console', message => { if(message.type()==='error') console.log('console:',message.text()); });
page.on('request', req => { if (req.url().includes('/bff/')) errors.push('Unexpected BFF request'); });
await page.route('**/appsettings.Test.json', route => route.fulfill({json:{ BillingApi: { BaseUrl: 'https://api.test/api/' }, Authentication:{Mode:'Oidc', Authority:'https://identity.test', ClientId:'billingui', ResponseType:'id_token token', DefaultScopes:['openid','profile','authorization','billing']}}}));
await page.route('https://identity.test/**', async route => {
 const url = new URL(route.request().url());
 if (url.pathname.endsWith('openid-configuration')) return route.fulfill({json:{issuer:'https://identity.test',authorization_endpoint:'https://identity.test/authorize',userinfo_endpoint:'https://identity.test/userinfo',end_session_endpoint:'https://identity.test/logout',jwks_uri:'https://identity.test/keys',response_types_supported:['id_token token'],subject_types_supported:['public'],id_token_signing_alg_values_supported:['RS256']}});
 if(url.pathname === '/keys') return route.fulfill({json:{keys:[jwk]}});
 if(url.pathname === '/userinfo') return route.fulfill({json:{sub:'browser-test',name:'Browser Test'}});
 if(url.pathname === '/authorize') {
   const encode = object => Buffer.from(JSON.stringify(object)).toString('base64url');
   const now = Math.floor(Date.now()/1000);
   const payload = `${encode({alg:'RS256',typ:'JWT',kid:'test'})}.${encode({iss:'https://identity.test',aud:'billingui',sub:'browser-test',name:'Browser Test',nonce:url.searchParams.get('nonce'),iat:now,exp:now+3600,at_hash:createHash('sha256').update('browser-test-token').digest().subarray(0,16).toString('base64url')})}`;
   const id=payload+'.'+sign('RSA-SHA256',Buffer.from(payload),privateKey).toString('base64url');
   const fragment = new URLSearchParams({id_token:id,access_token:'browser-test-token',token_type:'Bearer',expires_in:'3600',scope:'openid profile authorization billing',state:url.searchParams.get('state')});
   return route.fulfill({status:302,headers:{location:url.searchParams.get('redirect_uri')+'#'+fragment}});
 }
 if(url.pathname === '/logout') { logouts++; return route.fulfill({status:302,headers:{location:url.searchParams.get('post_logout_redirect_uri')}}); }
 return route.fulfill({status:404});
});
await page.route('https://api.test/**', async route => {
 const request=route.request();
 assert.equal(request.headers()['authorization'],'Bearer browser-test-token');
 calls.push(new URL(request.url()).pathname);
 if(request.url().includes('reports.xlsx')) return route.fulfill({body:Buffer.from('test-report'),headers:{'Access-Control-Expose-Headers':'Content-Disposition','Content-Type':'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet','Content-Disposition':'attachment; filename="BillingReport.xlsx"'}});
 return route.fulfill({json:request.url().includes('/session') ? {name:'Browser Test',role:0,localOnly:false} : {items:[],total:0,page:1,pageSize:50}});
});
try {
 await page.goto(origin+'/BillingRequestTest/list');
 await page.getByText('Browser Test',{exact:true}).waitFor({timeout:25000});
 await page.goto(origin+'/BillingRequestTest/reporting');
 await page.getByLabel('From Date').fill('2026-01-01');
 const downloadPromise = page.waitForEvent('download');
 await page.getByRole('button',{name:'Get Report',exact:true}).click();
 const download=await downloadPromise;
 assert.equal(download.suggestedFilename(),'BillingReport.xlsx');
 await download.saveAs(path.resolve('tmp/browser-report-test.xlsx'));
 assert.equal(await fs.readFile('tmp/browser-report-test.xlsx','utf8'),'test-report');
 await page.screenshot({path:'tmp/direct-client-browser.png',fullPage:true});
 await page.getByRole('button',{name:'Sign out',exact:true}).click();
 await page.waitForURL(origin+'/BillingRequestTest/');
 await page.getByText('Browser Test',{exact:true}).waitFor();
 assert.equal(logouts,1);
 assert.deepEqual(errors,[]);
 console.log(JSON.stringify({oidc:'mock login/callback passed',directBearerCalls:calls,reportDownload:'passed',logout:'mock identity logout and return/re-login passed',pageErrors:errors,externalSystems:'none'}));
} catch(error) { console.log({ errors, calls, path: new URL(page.url()).pathname }); console.log(await page.locator('body').innerText()); throw error; }
finally {await browser.close(); await new Promise(resolve => server.close(resolve));}
