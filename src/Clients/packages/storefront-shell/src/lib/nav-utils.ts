/**
 * Checks whether a navigation link is active for the current pathname.
 * Matches the exact path or any nested child route.
 * @param pathname - Current router pathname.
 * @param href - Navigation link target path.
 * @returns `true` if `pathname` matches `href` or starts with `${href}/`.
 */
export function isNavActive(pathname: string, href: string): boolean {
  return pathname === href || pathname.startsWith(`${href}/`);
}
