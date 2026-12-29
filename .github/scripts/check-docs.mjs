import {readFileSync, existsSync, readdirSync} from "node:fs";
import {dirname, resolve} from "node:path";
import assert from "node:assert/strict";
const read = p => readFileSync(p,"utf8");
const source = read("Unity/Lite/RippleXA.cs");
const version = source.match(/const string Version = "(\d+\.\d+\.\d+)"/)[1];
const root="Unity/Lite/";
for (const file of ["CHANGELOG.md","docs/validation.md"]) {
  const firstRelease=read(root+file).match(/^## Unity Lite (\d+\.\d+\.\d+)$/m)?.[1];
  assert.equal(firstRelease,version,file+" must document the current runtime first");
}
const tag=process.env.GITHUB_REF_TYPE==="tag" ? process.env.GITHUB_REF_NAME : "";
if(tag.startsWith("unity-lite-")) assert.equal(tag,"unity-lite-v"+version);
const markdown=dir=>readdirSync(dir).filter(n=>n.endsWith(".md")).map(n=>dir+"/"+n);
for(const file of [...markdown("."),...markdown("Unity"),...markdown("Unity/Lite"),...markdown(root+"docs"),...markdown("docs")]){
  const body = read(file);
  assert(!/\b(TODO|FIXME|TBD)\b|🔴|已知阻塞|待开发|待联调|待实现|仓库公开前/i.test(body),file+" contains internal notes");
  assert.equal((body.match(/^```/gm)||[]).length%2,0,file);
  if(["./README.md",root+"README.md",root+"CHANGELOG.md"].includes(file)) assert(body.includes(version),file);
  for(const [,url] of body.matchAll(/\]\(([^)]+)\)/g)){
    if(url.startsWith("https://")) continue;
    const [path,anchor]=url.split("#");
    const dest=path?resolve(dirname(file),path):file;
    assert(existsSync(dest),file+" → "+url);
    if(anchor)assert([...read(dest).matchAll(/^#+ (.+)$/gm)].some(m=>m[1].toLowerCase().replaceAll(" ","-")===anchor),url);
  }
}
for(const [,method] of source.matchAll(/public static (?:void|bool) (\w+)\(/g)){
  if(method!=="WriteBridge") assert(read(root+"docs/api.md").includes(method+"("),method);
}
console.log("Unity Lite docs OK",version);
