import { ChangeDetectorRef, Component, Input } from '@angular/core';
import { AccountService } from '../../core/services/account.service';
import { ChatService } from '../../core/services/chat.service';
import { ToastrService } from 'ngx-toastr';
import { catchError, map, Observable, of } from 'rxjs';
import { CommonModule } from '@angular/common';
import Swal from 'sweetalert2';

@Component({
  selector: 'app-user-profile',
  imports: [CommonModule],
  templateUrl: './user-profile.html',
  styleUrl: './user-profile.scss'
})
export class UserProfile {

  showEndNote:boolean = false;
  @Input() profile:string='';
  @Input() userEmail:string='';
  dropdownVisible:boolean = false;
  constructor(private accountService:AccountService, 
    private chatService:ChatService,private cdr: ChangeDetectorRef,private toastr: ToastrService) {}

  ngOnInit(): void {
  }

    endNote(){
    this.chatService.endNote().subscribe({
      next:(response)=>{
        if(response.success){
          // this.downloadNote(response.data);
          // this.showEndNote = false;
          // this.cdr.detectChanges();
          // this.toastr.success('Note downloaded successfully!');
          this.downloadNote(response.data).subscribe((success) => {
          if (success) {
            this.showEndNote = false;
            this.cdr.detectChanges();
            this.toastr.success('Note downloaded successfully!');
          } else {
            this.toastr.error('failed to download document');
          }
        });

        }
      }
    })
  }

    downloadNote(docId: string): Observable<boolean> {
    return this.chatService.downloadNote(docId).pipe(
      map((blob) => {
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `NotesAI-${docId}.docx`;
        a.click();
        window.URL.revokeObjectURL(url);
        return true;
      }),
      catchError((error) => {
        console.error('Download error:', error);
        return of(false);
      })
    );
  }
  
  showLogoutDropdown(){
    this.dropdownVisible = !this.dropdownVisible;
  }
  logout(){
    Swal.fire({
      title: 'Are you sure you want to logout?',
      showCancelButton: true,
      confirmButtonText: 'Logout',
      confirmButtonColor: '#d33',
      cancelButtonText: 'Cancel',
      icon: 'warning'
    }).then((result)=>{
      if(result.isConfirmed){
        localStorage.removeItem('auth-token');
        localStorage.removeItem('profile');
        window.location.href = '/login';
      }
    })

  }

}
