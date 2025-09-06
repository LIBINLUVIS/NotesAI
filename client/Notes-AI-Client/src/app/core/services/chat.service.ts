import { Observable } from "rxjs";
import { ApiService } from "./api.service";
import { Injectable } from "@angular/core";

@Injectable({
    providedIn: 'root'
})

export class ChatService{

constructor(private apiService:ApiService){}

sendMessage(message:string):Observable<any>{
    return this.apiService.getData(`Chat/chat?prompt=${message}`,0);
}

addNote(note:string):Observable<any>{
    const payload = {
        "Content":note
    }
    return this.apiService.postData('Chat/Add',payload);
}

getNoteStatus():Observable<any>{
  return this.apiService.getData('Chat/status',0);
}
endNote():Observable<any>{
    return this.apiService.postData('Chat/EndNote')
}
downloadNote(docId:string):Observable<any>{
    return this.apiService.getDataV1<Blob>(`Chat/download-doc?docId=${docId}`,0,undefined,false,'blob');
}


}