export interface ConfirmOptions {
  message: string;
  title?: string;
  confirmLabel?: string;
  cancelLabel?: string;
  danger?: boolean;
}

export function confirmAction(options: string | ConfirmOptions): Promise<boolean> {
  const config = typeof options === 'string' ? { message: options } : options;

  return new Promise((resolve) => {
    const dialog = document.createElement('dialog');
    dialog.className = 'confirm-dialog';

    const titleId = `confirm-dialog-title-${Date.now()}`;
    const messageId = `${titleId}-message`;

    const title = document.createElement('h2');
    title.id = titleId;
    title.textContent = config.title ?? 'Confirm';
    dialog.setAttribute('aria-labelledby', titleId);

    const message = document.createElement('p');
    message.id = messageId;
    message.className = 'confirm-dialog__message';
    message.textContent = config.message;
    dialog.setAttribute('aria-describedby', messageId);

    const actions = document.createElement('div');
    actions.className = 'confirm-dialog__actions';

    const cancel = document.createElement('button');
    cancel.type = 'button';
    cancel.className = 'btn btn--small';
    cancel.textContent = config.cancelLabel ?? 'Cancel';

    const confirm = document.createElement('button');
    confirm.type = 'button';
    confirm.className = config.danger ? 'btn btn--small btn--danger' : 'btn btn--small btn--primary';
    confirm.textContent = config.confirmLabel ?? 'Confirm';

    let settled = false;
    const finish = (value: boolean) => {
      if (settled) {
        return;
      }

      settled = true;
      if (dialog.open) {
        dialog.close();
      }
      dialog.remove();
      resolve(value);
    };

    cancel.addEventListener('click', () => finish(false));
    confirm.addEventListener('click', () => finish(true));
    dialog.addEventListener('cancel', (event) => {
      event.preventDefault();
      finish(false);
    });
    dialog.addEventListener('click', (event) => {
      if (event.target === dialog) {
        finish(false);
      }
    });
    dialog.addEventListener('close', () => finish(false));

    actions.append(cancel, confirm);
    dialog.append(title, message, actions);
    document.body.appendChild(dialog);
    dialog.showModal();
    (config.danger ? cancel : confirm).focus();
  });
}
