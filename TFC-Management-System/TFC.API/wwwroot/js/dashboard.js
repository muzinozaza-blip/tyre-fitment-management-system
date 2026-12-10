
async function getCurrentUser() {
    try {
        const response = await fetch("/api/Auth/me", { cache: "no-store" });
        if (!response.ok) {
            localStorage.removeItem("tfcUser");
            window.location.href = "/";
            return null;
        }
        const user = await response.json();
        localStorage.setItem("tfcUser", JSON.stringify(user));
        return user;
    } catch {
        localStorage.removeItem("tfcUser");
        window.location.href = "/";
        return null;
    }
}
function getUser(){const raw=localStorage.getItem("tfcUser");return raw?JSON.parse(raw):null;}
async function setupDashboard(expectedRoles){
    const user=await getCurrentUser(); if(!user)return;
    if(!expectedRoles.includes(user.role)){window.location.href="/";return;}
    document.querySelectorAll("[data-user-name]").forEach(x=>x.textContent=user.firstName||user.username||"User");
    document.querySelectorAll("[data-user-role]").forEach(x=>x.textContent=user.role||"");
    if(user.role!=="Customer")showCentre();
}
async function showCentre(){
    try{
        const c=await api("/api/Staff/my-centre");
        const head=document.querySelector(".page-head");if(!head||document.getElementById("centreBadge"))return;
        const b=document.createElement("span");b.id="centreBadge";b.className="badge";b.style.marginLeft="8px";b.textContent="📍 "+c.name;
        const role=head.querySelector("[data-user-role]");(role&&role.parentNode?role.parentNode:head).appendChild(b);
        if(role)role.after(b);
    }catch{}
}
async function logout(){
    try{await fetch("/api/Auth/logout",{method:"POST"});}finally{localStorage.removeItem("tfcUser");window.location.href="/";}
}
function esc(v){return String(v??"").replace(/[&<>"']/g,m=>({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"}[m]));}
function showMessage(id,text,type="info"){
    const el=document.getElementById(id); if(!el)return;
    el.textContent=text;el.className="message "+(type==="error"?"error":type==="success"?"success":"");el.style.display="block";
    clearTimeout(el._timer);el._timer=setTimeout(()=>el.style.display="none",5000);
}
async function api(url,options={}){
    const response=await fetch(url,{credentials:"same-origin",...options});
    const data=await response.json().catch(()=>({}));
    if(!response.ok)throw new Error(data.message||"Something went wrong.");
    return data;
}
