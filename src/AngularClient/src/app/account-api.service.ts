import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../environments/environment';
import { AccountStatusResponse, CreateServiceRequestRequest, CreateServiceRequestResponse } from './account.models';

@Injectable({ providedIn: 'root' })
export class AccountApiService {
  constructor(private readonly http: HttpClient) {}

  checkAccount(customerId: string, correlationId: string): Observable<AccountStatusResponse> {
    return this.http.get<AccountStatusResponse>(
      `${environment.apiBaseUrl}/customers/${encodeURIComponent(customerId)}/account-status`,
      { headers: this.headers(correlationId) }
    );
  }

  createServiceRequest(request: CreateServiceRequestRequest, correlationId: string): Observable<CreateServiceRequestResponse> {
    return this.http.post<CreateServiceRequestResponse>(
      `${environment.apiBaseUrl}/service-requests`,
      request,
      { headers: this.headers(correlationId) }
    );
  }

  private headers(correlationId: string): HttpHeaders {
    return new HttpHeaders({ 'X-Correlation-ID': correlationId });
  }
}
