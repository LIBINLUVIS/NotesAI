import { Routes } from '@angular/router';
import { AuthGuard } from './core/guards/auth-guard';

export const routes: Routes = [
    {
    path: '',
    loadComponent: () => import('./Pages/login/login').then(m => m.Login)
    },
    {
    path: 'login',
    loadComponent: () => import('./Pages/login/login').then(m => m.Login)
    },
    {
    path: 'chat',canActivate:[AuthGuard],
    loadComponent: () => import('./Pages/chat/chat').then(m => m.Chat)
    },
    {
    path: 'login-callback',
    loadComponent: () => import('./Pages/login-callback/login-callback').then(m => m.LoginCallback)
    },
];
