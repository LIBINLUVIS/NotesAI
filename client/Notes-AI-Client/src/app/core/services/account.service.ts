import { Injectable } from "@angular/core";
import { User } from "../Interfaces/user";
import { ApiService } from "./api.service";
import { Observable } from "rxjs";

@Injectable({
    providedIn: 'root'
})

export class AccountService{
    constructor(private apiService: ApiService) {}
    isAuthenticated():boolean{
        return localStorage.getItem('auth-token') !==null;
    }
    getToken():string{
        return localStorage.getItem('auth-token') || '';
    }
    getProfile():Observable<any>{
        // const email = localStorage.getItem('email') || '';
        // const profile = localStorage.getItem('profile') || '';
        // return { email, profile };
        return this.apiService.getData('Account/user-info',0);
    }
}