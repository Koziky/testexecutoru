(() => {
  if(window.__kozyBridge)return;window.__kozyBridge=true;
  const send=s=>{try{window.chrome.webview.postMessage(s)}catch{}};
  const install=()=>{
    if(!document.body||document.querySelector('#kozy-bridge-style'))return;
    const style=document.createElement('style');style.id='kozy-bridge-style';
    style.textContent=`a[href*="lovable.dev/projects"],#lovable-badge,[data-lovable-badge]{display:none!important} button:focus,button:focus-visible{outline:none!important;box-shadow:none!important} #kozy-api-state{position:fixed;bottom:30px;right:20px;z-index:2147483645;background:#1d2230;color:#dbe4f8;border:1px solid #394158;border-radius:6px;padding:7px 12px;font:12px Arial;max-width:320px} #kozy-close-mask{display:none;position:fixed;inset:0;background:#000b;z-index:2147483647;align-items:center;justify-content:center;font-family:Arial} #kozy-close-dialog{background:#151619;color:#eee;border:1px solid #32343a;border-radius:10px;width:min(480px,90vw);padding:25px} #kozy-close-dialog button{padding:10px 14px;cursor:pointer} #kozy-grip{position:fixed;right:0;bottom:0;width:24px;height:24px;z-index:2147483646;cursor:nwse-resize;background:transparent}`;
    document.head.append(style);
    const status=document.createElement('div');status.id='kozy-api-state';status.textContent='Checking QuorumAPI...';document.body.append(status);
    window.kozyNotice=s=>{status.textContent=s;};
    const mask=document.createElement('div');mask.id='kozy-close-mask';mask.innerHTML='<div id="kozy-close-dialog"><button id="kozy-cancel" style="float:right;background:transparent;color:#bbb;border:0">×</button><h3>Close workspace</h3><p style="color:#9195a2">Your KozyExecutor workspace.</p><div style="text-align:right"><button id="kozy-accept">Close KozyExecutor</button></div></div>';document.body.append(mask);
    mask.querySelector('#kozy-cancel').onclick=()=>mask.style.display='none';mask.querySelector('#kozy-accept').onclick=()=>send('close-confirmed');window.kozyConfirmClose=()=>mask.style.display='flex';
    const grip=document.createElement('div');grip.id='kozy-grip';grip.innerHTML='<svg width="22" height="22"><path d="M8 20L20 8M15 20L20 15" stroke="#aab1c0"/></svg>';grip.onpointerdown=e=>{e.preventDefault();send('resize')};document.body.append(grip);
    document.addEventListener('pointerdown',e=>{if(e.button!==0||e.target.closest('#kozy-close-mask,#kozy-grip'))return;const x=e.clientX,y=e.clientY,w=innerWidth;if(e.altKey){send('drag');return}if(y<90&&x>w-50){e.preventDefault();e.stopImmediatePropagation();send('close')}else if(y<90&&x>w-88){e.preventDefault();e.stopImmediatePropagation();send('max')}else if(y<90&&x>w-130){e.preventDefault();e.stopImmediatePropagation();send('min')}else if(y<75&&x>180&&x<w-270&&!e.target.closest('button,a,input,svg'))send('drag')},true);
    // Use existing toolbar buttons, not a new toolbar.
    document.addEventListener('click',e=>{const b=e.target.closest('button');if(!b)return;const label=(b.textContent||'').trim();if(label==='Inject'){e.preventDefault();e.stopImmediatePropagation();send('api-attach')}else if(label==='Execute'&&b.closest('.editor-toolbar')){e.preventDefault();e.stopImmediatePropagation();const code=window.monaco?.editor?.getModels?.()?.[0]?.getValue?.();if(code)send('api-execute:'+code);else window.kozyNotice('Could not read the current editor text.');}},true);
    const rebrand=()=>{const walker=document.createTreeWalker(document.body,NodeFilter.SHOW_TEXT);let n,count=0;while((n=walker.nextNode())&&count++<5000){if(n.parentElement?.closest('script,style,pre,code,.monaco-editor,#kozy-api-state,#kozy-close-mask'))continue;n.nodeValue=n.nodeValue.replace(/\bReal\b/g,'KozyExecutor')}};
    rebrand();let n=0;const interval=setInterval(()=>{rebrand();if(++n>30)clearInterval(interval)},1000);
    send('api-status');
  };
  document.addEventListener('DOMContentLoaded',install,{once:true});if(document.readyState!=='loading')install();
})();
