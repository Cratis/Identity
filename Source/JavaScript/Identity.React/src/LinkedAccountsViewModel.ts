// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useRef, useState } from 'react';
import { ForCurrentAccount, type LinkedAccountKeys } from '@cratis/identity/Accounts';
import { UnlinkUpstreamKey } from '@cratis/identity/Accounts/Linking/Unlinking';
import { ConfirmLink } from '@cratis/identity/Accounts/Linking/Confirming';
import { RejectLink } from '@cratis/identity/Accounts/Linking/Rejecting';

/** The state the server reports for a confirmed link. */
export const confirmedState = 'confirmed';

/** Display and interaction state; the server scopes every query and command to the signed-in account. */
export interface LinkedAccountsViewModel {
    confirmed: readonly LinkedAccountKeys[];
    pendingProposals: readonly LinkedAccountKeys[];
    loading: boolean;
    loadFailed: boolean;
    actionFailed: boolean;
    pending: boolean;
    selected?: LinkedAccountKeys;
    refresh(): void;
    select(key: LinkedAccountKeys): void;
    cancel(): void;
    unlink(): Promise<void>;
    confirmProposal(proposal: LinkedAccountKeys): Promise<void>;
    rejectProposal(proposal: LinkedAccountKeys): Promise<void>;
}

/** Uses the host's Arc session/transport; no subject or account is ever supplied by the caller. */
export function useLinkedAccounts(): LinkedAccountsViewModel {
    const [query, refresh] = ForCurrentAccount.use();
    const [unlinkCommand] = UnlinkUpstreamKey.use();
    const [confirmCommand] = ConfirmLink.use();
    const [rejectCommand] = RejectLink.use();
    const [selected, select] = useState<LinkedAccountKeys>();
    const [pending, setPending] = useState(false);
    const [actionFailed, setActionFailed] = useState(false);
    const inFlight = useRef(false);

    async function run(action: () => Promise<{ isSuccess: boolean }>, onSuccess?: () => void) {
        if (inFlight.current) return;
        inFlight.current = true;
        setPending(true);
        setActionFailed(false);
        try {
            const result = await action();
            if (!result.isSuccess) {
                setActionFailed(true);
                return;
            }
            onSuccess?.();
            await refresh();
        } catch {
            setActionFailed(true);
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
        actionFailed,
        pending,
        selected,
        refresh: () => { void refresh(); },
        select: key => { if (!inFlight.current) { setActionFailed(false); select(key); } },
        cancel: () => { if (!inFlight.current) select(undefined); },
        unlink: async () => {
            if (!selected) return;
            await run(() => {
                unlinkCommand.linkId = selected.linkId;
                return unlinkCommand.execute();
            }, () => select(undefined));
        },
        confirmProposal: proposal => run(() => {
            confirmCommand.proposalId = proposal.linkId;
            return confirmCommand.execute();
        }),
        rejectProposal: proposal => run(() => {
            rejectCommand.proposalId = proposal.linkId;
            return rejectCommand.execute();
        })
    };
}
