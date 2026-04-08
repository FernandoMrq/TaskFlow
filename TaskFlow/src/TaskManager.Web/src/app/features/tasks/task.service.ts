import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import type {
  ChangeTaskStatusRequest,
  CreateTaskRequest,
  ListTasksParams,
  PagedResult,
  TaskDto,
  TaskSummaryDto,
  UpdateTaskRequest,
} from './models/task.models';

/** Must match `TasksController.TimezoneOffsetMinutesHeader` in TaskManager.Api. */
const TIMEZONE_OFFSET_MINUTES_HEADER = 'X-Timezone-Offset-Minutes';

/**
 * HTTP client for `/api/tasks` — list, CRUD, and status changes.
 *
 * @remarks Mutating calls send `X-Timezone-Offset-Minutes` so the API aligns "today" with the browser calendar for due-date rules.
 */
@Injectable({ providedIn: 'root' })
export class TaskService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/tasks`;

  /** JS Date.getTimezoneOffset() so the API can align "today" with the browser calendar. */
  private taskMutationHeaders(): HttpHeaders {
    return new HttpHeaders({
      [TIMEZONE_OFFSET_MINUTES_HEADER]: String(new Date().getTimezoneOffset()),
    });
  }

  list(params: ListTasksParams): Observable<PagedResult<TaskSummaryDto>> {
    let httpParams = new HttpParams()
      .set('page', String(params.page))
      .set('pageSize', String(params.pageSize));
    if (params.status != null && params.status !== '') {
      httpParams = httpParams.set('status', params.status);
    }
    if (params.sortBy) {
      httpParams = httpParams.set('sortBy', params.sortBy);
    }
    if (params.sortDir) {
      httpParams = httpParams.set('sortDir', params.sortDir);
    }
    return this.http.get<PagedResult<TaskSummaryDto>>(this.baseUrl, { params: httpParams });
  }

  getById(id: string): Observable<TaskDto> {
    return this.http.get<TaskDto>(`${this.baseUrl}/${id}`);
  }

  create(body: CreateTaskRequest): Observable<TaskDto> {
    return this.http.post<TaskDto>(this.baseUrl, body, { headers: this.taskMutationHeaders() });
  }

  update(id: string, body: UpdateTaskRequest): Observable<TaskDto> {
    return this.http.put<TaskDto>(`${this.baseUrl}/${id}`, body, { headers: this.taskMutationHeaders() });
  }

  changeStatus(id: string, body: ChangeTaskStatusRequest): Observable<TaskDto> {
    return this.http.patch<TaskDto>(`${this.baseUrl}/${id}/status`, body);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
