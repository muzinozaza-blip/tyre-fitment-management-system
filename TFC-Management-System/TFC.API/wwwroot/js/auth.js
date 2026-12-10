
const form=document.getElementById("loginForm"),message=document.getElementById("message");
function showMessage(text,type="info"){message.textContent=text;message.className="message "+(type==="error"?"error":type==="success"?"success":"");message.style.display="block";}
if(form)form.addEventListener("submit",async e=>{
 e.preventDefault();showMessage("Signing you in...");
 try{
  const response=await fetch("/api/Auth/login",{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify({username:document.getElementById("username").value.trim(),password:document.getElementById("password").value})});
  const data=await response.json().catch(()=>({}));
  if(!response.ok){showMessage(data.message||"Invalid username or password.","error");return;}
  localStorage.setItem("tfcUser",JSON.stringify(data));
  if(data.role==="Admin")location.href="/admin.html";else if(data.role==="Manager")location.href="/manager.html";else if(data.role==="Staff")location.href="/staff.html";else location.href="/customer.html";
 }catch(error){showMessage("Could not connect to the server.","error");}
});
