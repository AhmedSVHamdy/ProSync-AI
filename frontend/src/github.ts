export function isValidGitHubRepositoryUrl(value: string): boolean {
  if (!value.trim()) return true;

  try {
    const url = new URL(value.trim());
    const segments = url.pathname.split('/').filter(Boolean);
    return (url.protocol === 'https:' || url.protocol === 'http:')
      && url.hostname.toLowerCase() === 'github.com'
      && segments.length >= 2
      && !url.search
      && !url.hash;
  } catch {
    return false;
  }
}

export const githubRepositoryMessage = 'Enter a GitHub repository URL such as https://github.com/owner/repository.';
