import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { retry } from 'rxjs/operators';

@Injectable({
  providedIn: 'root',
})
export class ApiService {
  constructor(private httpClient: HttpClient) { }

  getBaseUrl() {
    return environment.apiEndPoint + '/';
  }

  postData(
    endpoint: string,
    postData?: any,
    headers?: HttpHeaders,
    retryCount?: number,
    postParams?: HttpParams
  ) {
    return this.httpClient
      .post(this.getBaseUrl() + endpoint, postData, {
        headers: headers,
        params: postParams
      })
      .pipe(retry(retryCount));
  }

  putData(
    endpoint: string,
    postData?: any,
    headers?: HttpHeaders,
    retryCount?: number,
    postParams?: HttpParams
  ) {
    return this.httpClient
      .put(this.getBaseUrl() + endpoint, postData, {
        headers: headers,
        params: postParams,
      })
      .pipe(retry(retryCount));
  }

  getData(endPoint: string, retryCount: number, getParams?: HttpParams, isExternalApi?: boolean) {
    const url = isExternalApi == true ? endPoint : this.getBaseUrl() + endPoint;
    return this.httpClient
      .get(url, { params: getParams })
      .pipe(retry(retryCount));
  }
//   getDataWithUrl(endPoint: string, retryCount: number, getParams?: HttpParams, isExternalApi?: boolean) {
//     const url = isExternalApi == true ? endPoint : this.getBaseUrl() + endPoint + getParams.toString().replace(/\+/gi, '%2B');
//     return this.httpClient
//       .get(url)
//       .pipe(retry(retryCount));
//   }
  getFormData(
    endPoint: string,
    headers: HttpHeaders,
    retryCount: number,
    getParams?: HttpParams
  ) {
    const url = this.getBaseUrl() + endPoint;
    return this.httpClient
      .get(url, { headers: headers, params: getParams, responseType: 'blob' })
      .pipe(retry(retryCount));
  }

  deleteData(
    endpoint: string,
    headers?: HttpHeaders,
    retryCount?: number,
    postParams?: HttpParams
  ) {
    return this.httpClient
      .delete(this.getBaseUrl() + endpoint, {
        headers: headers,
        params: postParams,
      })
      .pipe(retry(retryCount));
  }

  patchData(
    endpoint: string,
    postData?: any,
    headers?: HttpHeaders,
    retryCount?: number,
    postParams?: HttpParams
  ) {
    return this.httpClient
      .patch(this.getBaseUrl() + endpoint, postData, {
        headers: headers,
        params: postParams,
      })
      .pipe(retry(retryCount));
  }

  deleteDataV1(
    endpoint: string,
    headers?: HttpHeaders,
    retryCount?: number,
    postParams?: HttpParams,
    postData?: any
  ) {
    return this.httpClient
      .request('delete', this.getBaseUrl() + endpoint, {
        body: postData,
        headers: headers,
        params: postParams,
      })
      .pipe(retry(retryCount));
  }

  getDataV1<T>(
  endPoint: string,
  retryCount: number,
  getParams?: HttpParams,
  isExternalApi?: boolean,
  responseType: 'json' | 'blob' | 'text' = 'json'
) {
  const url = isExternalApi ? endPoint : this.getBaseUrl() + endPoint;
  return this.httpClient
    .get<T>(url, { params: getParams, responseType: responseType as any })
    .pipe(retry(retryCount));
}

}
