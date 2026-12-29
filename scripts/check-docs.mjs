import {readFileSync, existsSync} from "node:fs";
import {dirname, resolve} from "node:path";
import assert from "node:assert/strict";
const read = p => readFileSync(p,"utf8");
const source = read("Unity/Lite/RippleXA.cs");
const version = source.match(/const string Version = "(\d+\.\d+\.\d+)"/)[1];
for(const file of ["LICENSE.md","docs/index.md","docs/api.md","docs/privacy.md","docs/examples.md","docs/platforms.md","docs/play.md","docs/qa.md","Unity/Lite/README.md","CHANGELOG.md","AGENTS.md","README.md"]){
  const body = read(file);
  assert(!/\b(TODO|FIXME|TBD)\b|🔴|已知阻塞|待开发|待联调|待实现|仓库公开前/i.test(body),file+" contains internal notes");
  assert.equal((body.match(/^```/gm)||[]).length%2,0,file);
  if(!file.startsWith("docs/") && file!=="AGENTS.md" && file!=="LICENSE.md") assert(body.includes(version),file);
  for(const [,url] of body.matchAll(/\]\(([^)]+)\)/g)){
    if(url.startsWith("https://")) continue;
    const [path,anchor]=url.split("#");
    const dest=path?resolve(dirname(file),path):file;
    assert(existsSync(dest),file+" → "+url);
    if(anchor)assert([...read(dest).matchAll(/^#+ (.+)$/gm)].some(m=>m[1].toLowerCase().replaceAll(" ","-")===anchor),url);
  }
}
for(const [,method] of source.matchAll(/public static (?:void|bool) (\w+)\(/g)){
  if(method!=="WriteBridge") assert(read("docs/api.md").includes(method+"("),method);
}
console.log("Unity Lite docs OK",version);
