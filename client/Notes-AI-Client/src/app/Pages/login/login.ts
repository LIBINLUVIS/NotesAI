import { Component } from '@angular/core';

@Component({
  selector: 'app-login',
  imports: [],
  templateUrl: './login.html',
  styleUrl: './login.scss'
})
export class Login {

  constructor(){}

  ngOnInit():void {
    // Perform any initialization logic here
  }


  loginWithGoogle(): void {
    const url = "http://localhost:5073/api/Account/redirect/google/";
    window.location.href = url;
  }
  
}
