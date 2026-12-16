// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MembersView, MembersViewProps } from '../MembersView';

afterEach(cleanup);

const ada = { identityProvider: 'github', subject: 'ada' };

const renderMembers = (overrides: Partial<MembersViewProps> = {}) => {
    const props: MembersViewProps = {
        members: [{ member: ada, roles: ['Maintainer'], effectiveRoles: ['Maintainer', 'Viewer'] }],
        roles: ['Maintainer', 'Viewer'],
        onAssign: vi.fn(),
        onWithdraw: vi.fn(),
        ...overrides
    };
    render(<MembersView {...props} />);
    return props;
};

describe('when rendering the members', () => {
    it('shows a member with the roles that are effective for them', () => {
        renderMembers();
        expect(screen.getByText('ada (github)')).toBeDefined();
        expect(screen.getAllByRole('cell').some(cell => cell.textContent === 'MaintainerViewer')).toBe(true);
    });

    it('shows the name and email of a member who has a profile, and a member with no role', () => {
        renderMembers({ members: [{ member: ada, roles: [], effectiveRoles: [], name: 'Ada Lovelace', email: 'ada@example.org' }] });
        expect(screen.getByText('Ada Lovelace')).toBeDefined();
        expect(screen.getByText('ada@example.org')).toBeDefined();
        expect(screen.getByText('(ada (github))')).toBeDefined();
    });

    it('withdraws the assigned role clicked', () => {
        const props = renderMembers();
        fireEvent.click(screen.getByRole('button', { name: 'Withdraw Maintainer from ada (github)' }));
        expect(props.onWithdraw).toHaveBeenCalledWith(ada, 'Maintainer');
    });

    it('does not assign before a member and a role are given', () => {
        renderMembers();
        expect((screen.getByRole('button', { name: 'Assign' }) as HTMLButtonElement).disabled).toBe(true);
    });

    it('assigns the role chosen to the member typed', () => {
        const props = renderMembers();
        fireEvent.change(screen.getByLabelText('Identity provider'), { target: { value: 'github' } });
        fireEvent.change(screen.getByLabelText('Subject'), { target: { value: 'grace' } });
        fireEvent.change(screen.getByLabelText('Role'), { target: { value: 'Viewer' } });
        fireEvent.click(screen.getByRole('button', { name: 'Assign' }));
        expect(props.onAssign).toHaveBeenCalledWith({ identityProvider: 'github', subject: 'grace' }, 'Viewer');
    });

    it('says when nobody holds a role', () => {
        renderMembers({ members: [] });
        expect(screen.getByText('Nobody holds a role in this tenant yet.')).toBeDefined();
    });
});
