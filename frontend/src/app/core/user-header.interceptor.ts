import { HttpInterceptorFn } from '@angular/common/http';

const DEFAULT_USER = 'sofia.ramirez@empresa.com';

export const userHeaderInterceptor: HttpInterceptorFn = (request, next) =>
  next(request.clone({ setHeaders: { 'X-User': DEFAULT_USER } }));
