import { environment } from '../../../environments/environment';

/** Resolve relative upload paths (`/uploads/...`) against the API host. Absolute URLs pass through. */
export function resolveMediaUrl(url: string | null | undefined): string {
  if (!url) {
    return '';
  }

  if (/^https?:\/\//i.test(url)) {
    return url;
  }

  const origin = environment.apiBaseUrl.replace(/\/api\/?$/, '');
  return `${origin}${url.startsWith('/') ? url : `/${url}`}`;
}
