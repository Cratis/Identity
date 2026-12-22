// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { LinkedAccountsView } from '../LinkedAccounts';
import type { LinkedAccountsViewModel } from '../LinkedAccountsViewModel';

vi.mock('@cratis/identity/Accounts', () => ({}));
afterEach(cleanup);

const linked = { linkId: 'link-1', connectionId: 'c1', idpIssuer: 'https://idp.example', displayIdentifier: '<script>me</script>', linkedAt: new Date('2026-11-01T12:00:00Z'), state: 'confirmed' };
const proposal = { linkId: 'proposal-1', connectionId: 'c2', idpIssuer: 'https://other.example', state: 'proposed' };

function model(overrides: Partial<LinkedAccountsViewModel> = {}): LinkedAccountsViewModel {
    return {
        confirmed: [], pendingProposals: [], loading: false, loadFailed: false, actionFailed: false, pending: false,
        refresh: vi.fn(), select: vi.fn(), cancel: vi.fn(), unlink: vi.fn(), confirmProposal: vi.fn(), rejectProposal: vi.fn(),
        ...overrides
    } as LinkedAccountsViewModel;
}

describe('when rendering linked accounts', () => {
    it('shows the empty state', () => {
        render(<LinkedAccountsView model={model()} />);
        expect(screen.getByText('No linked accounts.')).toBeDefined();
    });

    it('lists confirmed and pending keys as text', () => {
        const { container } = render(<LinkedAccountsView model={model({ confirmed: [linked as never], pendingProposals: [proposal as never] })} />);
        expect(screen.getByText('https://idp.example')).toBeDefined();
        expect(screen.getByText(linked.displayIdentifier)).toBeDefined();
        expect(container.querySelector('script')).toBeNull();
        expect(container.querySelector('time')?.dateTime).toBe(linked.linkedAt.toISOString());
        expect(screen.getByText('https://other.example')).toBeDefined();
        expect(screen.getByRole('button', { name: 'Confirm https://other.example' })).toBeDefined();
        expect(screen.getByRole('button', { name: 'Reject https://other.example' })).toBeDefined();
    });

    it('requests unlink confirmation without running the command', () => {
        const state = model({ confirmed: [linked as never] });
        render(<LinkedAccountsView model={state} />);
        fireEvent.click(screen.getByRole('button', { name: `Unlink ${linked.displayIdentifier}` }));
        expect(state.select).toHaveBeenCalledWith(linked);
        expect(state.unlink).not.toHaveBeenCalled();
    });

    it('confirms and rejects pending proposals', () => {
        const state = model({ pendingProposals: [proposal as never] });
        render(<LinkedAccountsView model={state} />);
        fireEvent.click(screen.getByRole('button', { name: 'Confirm https://other.example' }));
        fireEvent.click(screen.getByRole('button', { name: 'Reject https://other.example' }));
        expect(state.confirmProposal).toHaveBeenCalledWith(proposal);
        expect(state.rejectProposal).toHaveBeenCalledWith(proposal);
    });

    it('offers a re-sign-in action after a stale session refusal', () => {
        const reauthenticate = vi.fn();
        render(<LinkedAccountsView model={model({ actionFailed: true, failure: 'reauthentication', reauthenticate })} />);
        fireEvent.click(screen.getByRole('button', { name: 'Sign in again' }));
        expect(reauthenticate).toHaveBeenCalledOnce();
    });
});
