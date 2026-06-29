import { CurrencyPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { AccountApiService } from './account-api.service';
import { AccountStatusResponse, ApiProblem, CreateServiceRequestResponse } from './account.models';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [FormsModule, CurrencyPipe],
  template: `
    <main class="shell">
      <section class="hero">
        <p class="eyebrow">Request–Response Integration Demo</p>
        <h1>Field Service Account Validation</h1>
        <p>Angular checks a customer account through a .NET API before creating a service request.</p>
      </section>

      <section class="card">
        <div class="demo-ids">
          <strong>Try:</strong>
          <button type="button" (click)="useDemo('CUST-1001')">Active</button>
          <button type="button" (click)="useDemo('CUST-1002')">Suspended</button>
          <button type="button" (click)="useDemo('CUST-1003')">Past Due</button>
          <button type="button" (click)="useDemo('CUST-404')">Not Found</button>
          <button type="button" (click)="useDemo('CUST-ERROR')">Billing Error</button>
          <button type="button" (click)="useDemo('CUST-TIMEOUT')">Timeout</button>
        </div>

        <label for="customerId">Customer ID</label>
        <div class="row">
          <input id="customerId" [(ngModel)]="customerId" maxlength="64" placeholder="CUST-1001" (keyup.enter)="checkAccount()" />
          <button class="primary" type="button" [disabled]="loading || !customerId.trim()" (click)="checkAccount()">
            {{ loading ? 'Checking…' : 'Check account' }}
          </button>
        </div>

        @if (account) {
          <div class="result" [class.allowed]="account.canCreateServiceRequest" [class.blocked]="!account.canCreateServiceRequest">
            <div><span class="label">Account status</span><strong>{{ account.accountStatus }}</strong></div>
            <div><span class="label">Balance</span><strong>{{ account.balance | currency:'USD' }}</strong></div>
            <div><span class="label">Available credit</span><strong>{{ account.availableCredit | currency:'USD' }}</strong></div>
            <div><span class="label">Service request</span><strong>{{ account.canCreateServiceRequest ? 'Allowed' : 'Blocked' }}</strong></div>
          </div>
        }

        @if (errorMessage) {
          <div class="error" role="alert">
            <strong>{{ errorTitle }}</strong>
            <span>{{ errorMessage }}</span>
            @if (correlationId) { <small>Correlation ID: {{ correlationId }}</small> }
          </div>
        }
      </section>

      <section class="card">
        <h2>Create service request</h2>
        <p class="muted">The API repeats the account check before returning a new work-order reference.</p>
        <label for="serviceType">Service type</label>
        <input id="serviceType" [(ngModel)]="serviceType" maxlength="100" placeholder="HVAC repair" />
        <label for="description">Description</label>
        <textarea id="description" [(ngModel)]="description" maxlength="1000" rows="4" placeholder="No cooling from upstairs unit"></textarea>
        <button class="primary" type="button" [disabled]="loading || !customerId.trim() || !serviceType.trim() || !description.trim()" (click)="createServiceRequest()">
          Create service request
        </button>

        @if (createdRequest) {
          <div class="success" role="status">
            Service request <strong>{{ createdRequest.serviceRequestId }}</strong> was created for {{ createdRequest.customerId }}.
          </div>
        }
      </section>

      <section class="flow">
        <span>Angular</span><b>→</b><span>.NET Customer API</span><b>→</b><span>Billing API</span><b>→</b><span>Immediate response</span>
      </section>
    </main>
  `,
  styleUrl: '../styles.css'
})
export class AppComponent {
  customerId = 'CUST-1001';
  serviceType = 'HVAC repair';
  description = 'No cooling from upstairs unit';
  account?: AccountStatusResponse;
  createdRequest?: CreateServiceRequestResponse;
  errorTitle = '';
  errorMessage = '';
  correlationId = '';
  loading = false;

  constructor(private readonly api: AccountApiService) {}

  useDemo(customerId: string): void {
    this.customerId = customerId;
    this.account = undefined;
    this.createdRequest = undefined;
    this.clearError();
  }

  checkAccount(): void {
    this.createdRequest = undefined;
    this.account = undefined;
    this.clearError();
    const correlationId = crypto.randomUUID();
    this.loading = true;

    this.api.checkAccount(this.customerId.trim(), correlationId)
      .pipe(finalize(() => this.loading = false))
      .subscribe({
        next: (account) => {
          this.account = account;
          this.correlationId = account.correlationId;
        },
        error: (error: HttpErrorResponse) => this.showError(error, correlationId)
      });
  }

  createServiceRequest(): void {
    this.createdRequest = undefined;
    this.clearError();
    const correlationId = crypto.randomUUID();
    this.loading = true;

    this.api.createServiceRequest({
      customerId: this.customerId.trim(),
      serviceType: this.serviceType.trim(),
      description: this.description.trim()
    }, correlationId)
      .pipe(finalize(() => this.loading = false))
      .subscribe({
        next: (request) => {
          this.createdRequest = request;
          this.correlationId = request.correlationId;
        },
        error: (error: HttpErrorResponse) => this.showError(error, correlationId)
      });
  }

  private showError(error: HttpErrorResponse, fallbackCorrelationId: string): void {
    const problem = error.error as ApiProblem | null;
    this.errorTitle = problem?.title ?? 'Request failed';
    this.errorMessage = problem?.detail ?? 'The API could not complete this request.';
    this.correlationId = problem?.correlationId ?? error.headers.get('X-Correlation-ID') ?? fallbackCorrelationId;
  }

  private clearError(): void {
    this.errorTitle = '';
    this.errorMessage = '';
    this.correlationId = '';
  }
}
