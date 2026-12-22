// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useRef, useState } from 'react';
import { ForCurrentAccount, type LinkedAccountKeys } from '@cratis/identity/Accounts';
import { linkedAccountsPath, postLinkAction } from './linkedAccountsTransport';

/** The state the server reports for a confirmed link. */
export const confirmedState = 'confirmed';

/** Display and interaction state; the server scopes every query and command to the signed-in account. */
export interface LinkedAccountsViewModel {
    confirmed: readonly LinkedAccountKeys[];
    pendingProposals: readonly LinkedAccountKeys[];
    loading: boolean;
    loadFailed: boolean;
    actionFailed: boolean;
    failure?: 'reauthentication' | 'proof' | 'other';
    reauthenticate?(): void;
    pending: boolean;
    selected?: LinkedAccountKeys;
    refresh(): void;
    select(key: LinkedAccountKeys): void;
    cancel(): void;
    unlink(): Promise<void>;
    confirmProposal(proposal: LinkedAccountKeys): Promise<void>;
    rejectProposal(proposal: LinkedAccountKeys): Promise<void>;
}

/** Uses the host's Arc query and session-bound actions; no subject or account is supplied by the caller. */
export function useLinkedAccounts({ basePath = '' }: { basePath?: string } = {}): LinkedAccountsViewModel {
    const [query, refresh] = ForCurrentAccount.use();
    const [selected, select] = useState<LinkedAccountKeys>();
    const [pending, setPending] = useState(false);
    const [failure, setFailure] = useState<LinkedAccountsViewModel['failure']>();
    const inFlight = useRef(false);

    async function run(action: () => ReturnType<typeof postLinkAction>, onSuccess?: () => void) {
        if (inFlight.current) return;
        inFlight.current = true;
        setPending(true);
        setFailure(undefined);
        try {
            const result = await action();
            if (!result.isSuccess) {
                setFailure(result.error === 'reauthentication_required' ? 'reauthentication' : result.error === 'fresh_proof_required' ? 'proof' : 'other');
                return;
            }
            onSuccess?.();
            await refresh();
        } catch {
            setFailure('other');
        } finally {
            inFlight.current = false;
            setPending(false);
        }
    }

    const keys = query.data;

    return {
        confirmed: keys.filter(key => key.state === confirmedState),
        pendingProposals: keys.filter(key => key.state !== confirmedState),
        loading: query.isPerforming,
        loadFailed: !query.isPerforming && !query.isSuccess,
        actionFailed: failure !== undefined,
        failure,
        reauthenticate: () => {
            const returnUrl = window.location.pathname + window.location.search;
            window.location.assign(`${linkedAccountsPath(basePath)}/reauthenticate?${new URLSearchParams({ returnUrl })}`);
        },
        pending,
        selected,
        refresh: () => { void refresh(); },
        select: key => { if (!inFlight.current) { setFailure(undefined); select(key); } },
        cancel: () => { if (!inFlight.current) select(undefined); },
        unlink: async () => {
            if (!selected) return;
            await run(() => postLinkAction(basePath, `${encodeURIComponent(String(selected.linkId))}/unlink`), () => select(undefined));
        },
        confirmProposal: proposal => run(() => postLinkAction(basePath, `proposals/${encodeURIComponent(String(proposal.linkId))}/confirm`)),
        rejectProposal: proposal => run(() => postLinkAction(basePath, `proposals/${encodeURIComponent(String(proposal.linkId))}/reject`))
    };
}
