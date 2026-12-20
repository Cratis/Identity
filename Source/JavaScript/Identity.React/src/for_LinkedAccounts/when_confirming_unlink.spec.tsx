// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { act, cleanup, renderHook } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { useLinkedAccounts } from '../LinkedAccountsViewModel';

const transport = vi.hoisted(() => ({
    refresh: vi.fn(),
    unlink: { linkId: '', execute: vi.fn() },
    confirm: { proposalId: '', execute: vi.fn() },
    reject: { proposalId: '', execute: vi.fn() },
    query: { data: [] as unknown[], isPerforming: false, isSuccess: true }
}));
vi.mock('@cratis/identity/Accounts', () => ({ ForCurrentAccount: { use: () => [transport.query, transport.refresh] } }));
vi.mock('@cratis/identity/Accounts/Linking/Unlinking', () => ({ UnlinkUpstreamKey: { use: () => [transport.unlink] } }));
vi.mock('@cratis/identity/Accounts/Linking/Confirming', () => ({ ConfirmLink: { use: () => [transport.confirm] } }));
vi.mock('@cratis/identity/Accounts/Linking/Rejecting', () => ({ RejectLink: { use: () => [transport.reject] } }));

const linked = { linkId: 'link-1', idpIssuer: 'idp', state: 'confirmed' };
const proposal = { linkId: 'proposal-1', idpIssuer: 'idp2', state: 'proposed' };
afterEach(cleanup);
beforeEach(() => {
    vi.clearAllMocks();
    transport.query.data = [linked, proposal];
    for (const command of [transport.unlink, transport.confirm, transport.reject]) command.execute.mockResolvedValue({ isSuccess: true });
});

describe('when unlinking an account', () => {
    it('splits confirmed keys from pending proposals', () => {
        const { result } = renderHook(useLinkedAccounts);
        expect(result.current.confirmed).toEqual([linked]);
        expect(result.current.pendingProposals).toEqual([proposal]);
    });

    it('does not run before confirmation', async () => {
        const { result } = renderHook(useLinkedAccounts);
        act(() => result.current.select(linked as never));
        expect(transport.unlink.execute).not.toHaveBeenCalled();
        act(() => result.current.cancel());
        await act(() => result.current.unlink());
        expect(transport.unlink.execute).not.toHaveBeenCalled();
    });

    it('submits only the link id after confirmation and refreshes', async () => {
        const { result } = renderHook(useLinkedAccounts);
        act(() => result.current.select(linked as never));
        await act(() => result.current.unlink());
        expect(transport.unlink.linkId).toBe('link-1');
        expect(transport.unlink.execute).toHaveBeenCalledOnce();
        expect(transport.refresh).toHaveBeenCalledOnce();
        expect(result.current.selected).toBeUndefined();
    });

    it('keeps the selection and reports a refused unlink', async () => {
        transport.unlink.execute.mockResolvedValue({ isSuccess: false });
        const { result } = renderHook(useLinkedAccounts);
        act(() => result.current.select(linked as never));
        await act(() => result.current.unlink());
        expect(result.current.actionFailed).toBe(true);
        expect(result.current.selected).toBe(linked);
        expect(transport.refresh).not.toHaveBeenCalled();
    });

    it('confirms and rejects proposals by proposal id', async () => {
        const { result } = renderHook(useLinkedAccounts);
        await act(() => result.current.confirmProposal(proposal as never));
        expect(transport.confirm.proposalId).toBe('proposal-1');
        await act(() => result.current.rejectProposal(proposal as never));
        expect(transport.reject.proposalId).toBe('proposal-1');
        expect(transport.refresh).toHaveBeenCalledTimes(2);
    });
});
