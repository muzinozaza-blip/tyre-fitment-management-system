
const form=document.getElementById("registerForm"),message=document.getElementById("message");
function show(text,type="info"){message.textContent=text;message.className="message "+(type==="error"?"error":type==="success"?"success":"");message.style.display="block";}
form.addEventListener("submit",async e=>{
 e.preventDefault();const data=Object.fromEntries(new FormData(form));
 if(data.password!==document.getElementById("confirmPassword").value){show("Passwords do not match.","error");return;}
 if(data.password.length<8){show("Password must be at least 8 characters.","error");return;}
 show("Creating your account...");
 try{
  const r=await fetch("/api/Auth/register",{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify(data)});
  const d=await r.json().catch(()=>({}));
  if(!r.ok)throw new Error(d.message||"Registration failed.");
  show("Account created. Redirecting to login...","success");
  form.reset();setTimeout(()=>window.location.href="/#login",1000);
 }catch(err){show(err.message,"error");}
});
