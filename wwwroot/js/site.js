

// Enable Bootstrap tooltips globally
(function(){
  if (window.bootstrap) {
    document.addEventListener('DOMContentLoaded', function(){
      document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function(el){
        try { new bootstrap.Tooltip(el); } catch(e) { /* noop */ }
      });
    });
  }
})();


(function(){
  const serverSel=document.getElementById('serverSelect');
  const dbSel=document.getElementById('dbSelect');
  const sprocSel=document.getElementById('sprocSelect');

  async function loadDbs(){
    const srv=serverSel?.value;
    if(dbSel) dbSel.disabled=false;
    if(!srv){ return; }
    try{
      const res=await fetch(`/api/databases?server=${encodeURIComponent(srv)}`);
      if(!res.ok) throw new Error('HTTP '+res.status);
      const data=await res.json();
      let html='<option value="master">master</option>';
      for(const d of data){ html+=`<option value="${d.name}">${d.name}</option>`; }
      dbSel.innerHTML=html;
      dbSel.disabled=false;
    }catch(e){ console.error(e); }
  }
  function hideAllPanels(){ document.querySelectorAll('.sproc-params').forEach(p=>p.style.display='none'); }
  function showPanelFor(val){ hideAllPanels(); if(!val) return; const panel=document.querySelector(`.sproc-params[data-sproc="${val}"]`); if(panel){ panel.style.display='block'; const col=panel.querySelector('.accordion-collapse'); try{ if(window.bootstrap && col){ new bootstrap.Collapse(col,{toggle:true}); } else if(col){ col.classList.add('show'); } }catch{ if(col){ col.classList.add('show'); } } } }

  const form=document.getElementById('executeForm'), btn=document.getElementById('executeBtn'), spin=document.getElementById('execSpinner');
  form?.addEventListener('submit',()=>{ btn?.setAttribute('disabled','disabled'); spin?.classList.remove('d-none'); const data={}; new FormData(form).forEach((v,k)=>data[k]=v); sessionStorage.setItem('axe-last-form', JSON.stringify(data)); });

  document.addEventListener('DOMContentLoaded',()=>{
    loadDbs();
    const prev=sessionStorage.getItem('axe-last-form');
    if(prev && window.location.pathname.toLowerCase().includes('/blitz/index')){
      try{ const obj=JSON.parse(prev); Object.entries(obj).forEach(([k,v])=>{ const el=form?.querySelector(`[name="${CSS.escape(k)}"]`); if(!el) return; if(el.type==='checkbox'){ el.checked=(v==='on'||v==='true'||v==='1'); } else { el.value=v; } }); }catch{}
    }
    showPanelFor(sprocSel?.value||'');
    sprocSel?.addEventListener('change', ()=> showPanelFor(sprocSel.value));
  });
})();
