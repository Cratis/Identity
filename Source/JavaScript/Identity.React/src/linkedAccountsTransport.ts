// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export function linkedAccountsPath(basePath: string): string {
    return `${basePath.replace(/\/$/, '')}/connect/linked-accounts`;
}

export async function postLinkAction(basePath: string, path: string): Promise<{ isSuccess: boolean; error?: string }> {
    const root = linkedAccountsPath(basePath);
    const tokenResponse = await fetch(`${root}/antiforgery`, { credentials: 'same-origin' });
    if (!tokenResponse.ok) return { isSuccess: false };
    const { token } = await tokenResponse.json();
    if (typeof token !== 'string' || !token) return { isSuccess: false };

    const response = await fetch(`${root}/${path}`, {
        method: 'POST',
        credentials: 'same-origin',
        headers: { RequestVerificationToken: token }
    });
    if (response.status === 204) return { isSuccess: true };

    const body = await response.json().catch(() => undefined);
    return { isSuccess: false, error: typeof body?.error === 'string' ? body.error : undefined };
}
