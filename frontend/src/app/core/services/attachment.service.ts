import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from './api.service';
import { Attachment } from '../models/models';

@Injectable({ providedIn: 'root' })
export class AttachmentService {
  private api = inject(ApiService);

  getAttachments(projectId: string): Observable<Attachment[]> {
    return this.api.get<Attachment[]>(`/projects/${projectId}/attachments`);
  }

  uploadAttachment(projectId: string, file: File, uploadedById: string): Observable<Attachment> {
    const formData = new FormData();
    formData.append('file', file);
    formData.append('uploadedById', uploadedById);
    return this.api.upload<Attachment>(`/projects/${projectId}/attachments`, formData);
  }

  deleteAttachment(id: string): Observable<void> {
    return this.api.delete<void>(`/attachments/${id}`);
  }
}
