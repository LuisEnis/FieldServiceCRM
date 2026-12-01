import { Injectable, inject } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { Observable, map } from 'rxjs';
import { ConfirmDialog, ConfirmDialogData } from './confirm-dialog';

// Usage: this.confirm.confirm({ title: 'Archive?', message: '...' }).subscribe(ok => { if (ok) ... });
@Injectable({ providedIn: 'root' })
export class ConfirmService {
  private readonly dialog = inject(MatDialog);

  confirm(data: ConfirmDialogData): Observable<boolean> {
    return this.dialog
      .open<ConfirmDialog, ConfirmDialogData, boolean>(ConfirmDialog, {
        data,
        width: '420px',
        maxWidth: '95vw'
      })
      .afterClosed()
      // Closing the dialog some other way (Escape, clicking outside) counts as "no".
      .pipe(map(result => result === true));
  }
}