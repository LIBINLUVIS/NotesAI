import { Component, OnInit } from "@angular/core";
import { ActivatedRoute, Router } from "@angular/router";

@Component({
    selector:'login-callback',
    templateUrl:'./login-callback.html',
    standalone:true
})

export class LoginCallback implements OnInit{
    constructor(private route:ActivatedRoute,private router:Router) {}

    ngOnInit(): void {
        // Perform any initialization logic here
        this.route.queryParams.subscribe(params=>{
            const token = params['access_token'];
            const profile = params['profile'];
            if(token){
                localStorage.setItem('auth-token',token);
                localStorage.setItem('profile', profile);
                this.router.navigate(['/chat'])
            }else{
                this.router.navigate(['/login']);
            }
        })
    }
}