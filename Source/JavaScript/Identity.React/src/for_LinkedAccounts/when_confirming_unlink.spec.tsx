// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { act, cleanup, renderHook } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { useLinkedAccounts } from '../LinkedAccountsViewModel';

const transport = vi.hoisted(() => ({
    refresh: vi.fn(),
    query: { data: [] as unknown[], isPerforming: false, isSuccess: true }
}));
vi.mock('@cratis/identity/Accounts', () => ({ ForCurrentAccount: { use: () => [transport.query, transport.refresh] } }));

const linked = { linkId: 'link-1', idpIssuer: 'idp', state: 'confirmed' };
const proposal = { linkId: 'proposal-1', idpIssuer: 'idp2', state: 'proposed' };
const fetchAction = vi.fn<typeof fetch>();
afterEach(() => {
    cleanup();
    vi.unstubAllGlobals();
});
beforeEach(() => {
    transport.refresh.mockClear();
    transport.query.data = [linked, proposal];
    fetchAction.mockReset();
    fetchAction.mockResolvedValueOnce(Response.json({ token: 'request-token' }));
    vi.stubGlobal('fetch', fetchAction);
});

describe('when unlinking an account', () => {
    it('splits confirmed keys from pending proposals', () => {
        const { result } = renderHook(() => useLinkedAccounts());
        expect(result.current.confirmed).toEqual([linked]);
        expect(result.current.pendingProposals).toEqual([proposal]);
    });

    it('does not run before confirmation', async () => {
        const { result } = renderHook(() => useLinkedAccounts());
        act(() => result.current.select(linked as never));
        expect(fetchAction).not.toHaveBeenCalled();
        act(() => result.current.cancel());
        await act(() => result.current.unlink());
        expect(fetchAction).not.toHaveBeenCalled();
    });

    it('posts only the selected link id with a fresh token, once, then refreshes', async () => {
        fetchAction.mockResolvedValueOnce(new Response(null, { status: 204 }));
        const { result } = renderHook(() => useLinkedAccounts({ basePath: '/identity' }));
        act(() => result.current.select(linked as never));
        await act(async () => { await Promise.all([result.current.unlink(), result.current.unlink()]); });
        expect(fetchAction.mock.calls).toEqual([
            ['/identity/connect/linked-accounts/antiforgery', { credentials: 'same-origin' }],
            ['/identity/connect/linked-accounts/link-1/unlink', {
                method: 'POST', credentials: 'same-origin', headers: { RequestVerificationToken: 'request-token' }
            }]
        ]);
        expect(transport.refresh).toHaveBeenCalledOnce();
        expect(result.current.selected).toBeUndefined();
    });

    it.each([
        [404, 'link_not_available', 'other'],
        [403, 'reauthentication_required', 'reauthentication']
    ] as const)('keeps the selection and reports a refused unlink (%i)', async (status, error, failure) => {
        fetchAction.mockResolvedValueOnce(Response.json({ error }, { status }));
        const { result } = renderHook(() => useLinkedAccounts());
        act(() => result.current.select(linked as never));
        await act(() => result.current.unlink());
        expect(result.current.actionFailed).toBe(true);
        expect(result.current.failure).toBe(failure);
        expect(result.current.selected).toBe(linked);
        expect(transport.refresh).not.toHaveBeenCalled();
    });

    it('rejects by proposal id and refreshes', async () => {
        fetchAction.mockResolvedValueOnce(new Response(null, { status: 204 }));
        const { result } = renderHook(() => useLinkedAccounts());
        await act(() => result.current.rejectProposal(proposal as never));
        expect(fetchAction.mock.calls[1][0]).toBe('/connect/linked-accounts/proposals/proposal-1/reject');
        expect(transport.refresh).toHaveBeenCalledOnce();
    });

    it('reports missing confirmation proof without refreshing', async () => {
        fetchAction.mockResolvedValueOnce(Response.json({ error: 'fresh_proof_required' }, { status: 403 }));
        const { result } = renderHook(() => useLinkedAccounts());
        await act(() => result.current.confirmProposal(proposal as never));
        expect(fetchAction.mock.calls[1][0]).toBe('/connect/linked-accounts/proposals/proposal-1/confirm');
        expect(result.current.actionFailed).toBe(true);
        expect(result.current.failure).toBe('proof');
        expect(transport.refresh).not.toHaveBeenCalled();
    });
});
