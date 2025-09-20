import { CommonModule } from '@angular/common';
import { ChangeDetectorRef, Component, ElementRef, ViewChild, AfterViewChecked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AccountService } from '../../core/services/account.service';
import { ChatService } from '../../core/services/chat.service';
import { MarkdownModule, MarkdownService } from 'ngx-markdown';
import { ToastrService } from 'ngx-toastr';
import { catchError, map, Observable, of } from 'rxjs';
import { UserProfile } from '../../Components/user-profile/user-profile';
import Swal from 'sweetalert2';


@Component({
  selector: 'app-chat',
  templateUrl: './chat.html',
  imports: [CommonModule, FormsModule, UserProfile, MarkdownModule],
  styleUrls: ['./chat.scss']
})
export class Chat implements AfterViewChecked {
  @ViewChild('messagesContainer') messagesContainer!: ElementRef;
  
  dropdownOpen = true;
  message = '';
  messages: any[] = [];
  profile: string = '';
  userEmail: string = '';
  isLoading: boolean = false;
  showEndNote: boolean = false;
  buttonCount: number = 0;
  
  constructor(
    private accountService: AccountService, 
    private chatService: ChatService,
    private cdr: ChangeDetectorRef,
    private toastr: ToastrService
  ) {}

  ngOnInit(): void {
    //load user profile
    this.profile = localStorage.getItem('profile') || '';
    this.accountService.getProfile().subscribe({
      next:(response)=>{
        if(response.success){
          this.userEmail = response.data.email || 'hey@gmail.com'; 
          this.cdr.detectChanges();
        }
      }
    })

    this.getNoteStatus();
    this.cdr.detectChanges();
  }

  toggleDropdown() {
    this.dropdownOpen = !this.dropdownOpen;
  } 

  closeDropdown() {
    // Timeout to allow click event on dropdown menu before closing
    setTimeout(() => {
      this.dropdownOpen = false;
    }, 150);
  }

  logout() {
    // Implement your logout logic here
    alert('Logged out!');
    this.dropdownOpen = false;
  }

  ngAfterViewChecked(): void {
    this.scrollToBottom();
  }

  scrollToBottom(): void {
    try {
      if (this.messagesContainer) {
        this.messagesContainer.nativeElement.scrollTop = this.messagesContainer.nativeElement.scrollHeight;
      }
    } catch (err) {
      console.error('Error scrolling to bottom:', err);
    }
  }

  trackByMessageId(index: number, message: any): any {
    return message.msgId || message.buttonCount || index;
  }

  sendSuggestion(suggestion: string): void {
    this.message = suggestion;
    this.sendMessage();
  }

  sendMessage(): void {
    if (!this.message.trim() || this.isLoading) return;
    
    this.isLoading = true;
    const trimmedMessage = this.message.trim();
    this.buttonCount++;
    this.messages.push({ 
      from: 'me', 
      content: trimmedMessage, 
      rawContent: trimmedMessage, 
      msgId: this.buttonCount, 
      isResponseLoaded: false 
    });
    this.message = '';
    this.cdr.detectChanges();
    
    this.chatService.sendMessage(trimmedMessage).subscribe({
      next: (response) => {
        if (response.success) {
          this.isLoading = false;
          const userChat = this.messages.find(m => m.msgId === this.buttonCount);
          if (userChat) {
            userChat.isResponseLoaded = true;
          }
          this.messages.push({ 
            from: 'user', 
            content: response.data, 
            rawContent: response.data, 
            buttonCount: this.buttonCount, 
            noteAdded: false, 
            isLoading: false 
          });
          this.cdr.detectChanges();
        }
      },
      error: (error) => {
        this.isLoading = false;
        this.toastr.error('Failed to send message. Please try again.');
        console.error('Error sending message:', error);
        this.cdr.detectChanges();
      }
    });
  }

  addNote(msg:string,buttonCount:number){     
   
   const message = this.messages.find(m => m.buttonCount === buttonCount);
    if (message) {
      message.isLoading = true; // Set loading state to true
      this.cdr.detectChanges(); // Update the view
    }
  // this.messages.forEach(m=>{
  //   if(m.buttonCount===buttonCount){
  //     m.isLoading = true;
  //     this.cdr.detectChanges();
  //   }
  // })
   this.chatService.addNote(String(msg)).subscribe({
    next:(response)=>{
      if(response.success){
        // alert('Note added successfully!')
        this.toastr.success('Note added successfully!');
        this.showEndNote = true;
        // this.messages.forEach(m=>{
        // if(m.buttonCount===buttonCount){
        //   m.isLoading = false;
        //   m.noteAdded = true;
        // }
        // })
        if(message) {
          message.isLoading = false; // Set loading state to false
          message.noteAdded = true; // Mark note as added
        }
        this.cdr.detectChanges();
      }else{
        if(message){
          message.isLoading = false;
        }
        this.cdr.detectChanges();
        this.toastr.error('Failed to add note');
      }
    },
    error:(err)=>{
      console.error(err);
    },
    complete:()=>{
      console.log('Add note request completed.');
    }
   })
   
  }

  getNoteStatus(){
    this.chatService.getNoteStatus().subscribe({
      next:(response)=>{
        if(response.success){
           if(response.data==true){
              this.showEndNote = true;
              this.cdr.detectChanges();
           }
           if(response.data==false){
              this.showEndNote = false;
           }
        }else{

        }
      }
    })
  }

  endNote(){
    Swal.fire({
      title: 'Are you sure?',
      text: "You won't be able to add more to this note!",
      icon: 'warning',
      showCancelButton: true,
      confirmButtonColor: '#3085d6',
    }).then((result)=>{
      if(result.isConfirmed){
            this.chatService.endNote().subscribe({
      next:(response)=>{
        if(response.success){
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

  // downloadNote(docId:string):Observable<boolean>{
  //   this.chatService.downloadNote(docId).subscribe({
  //     next:(blob)=>{
  //       console.log(blob);
        
  //       const url = window.URL.createObjectURL(blob);
  //       const a = document.createElement('a');
  //       a.href = url;
  //       a.download = `NotesAI-${docId}.docx`;
  //       a.click();
  //       window.URL.revokeObjectURL(url);
  //       return true;
  //     },
  //     error:(error)=>{
  //       console.error('Download error:', error);
  //       return false;
  //     }
  //   })
  // }
}
