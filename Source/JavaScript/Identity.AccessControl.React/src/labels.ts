// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/**
 * The texts the access control pages show.
 */
export const labels = {
    tabs: { members: 'Members', groups: 'Groups', roles: 'Roles', systems: 'Systems', history: 'History', undeclared: 'Undeclared' },
    common: {
        loading: 'Loading…',
        failed: 'This could not be loaded.',
        unauthorized: 'You do not have access to this.',
        identityProvider: 'Identity provider',
        subject: 'Subject',
        role: 'Role',
        chooseRole: 'Choose a role',
        assign: 'Assign',
        withdraw: 'Withdraw',
        remove: 'Remove'
    },
    members: {
        title: 'Members',
        member: 'Member',
        direct: 'Assigned roles',
        effective: 'Effective roles',
        empty: 'Nobody holds a role in this tenant yet.'
    },
    groups: {
        title: 'Groups',
        name: 'Group name',
        define: 'Define group',
        members: 'Members',
        roles: 'Roles',
        addMember: 'Add member',
        empty: 'This tenant has no groups.'
    },
    roles: {
        title: 'Roles',
        description: 'What the product declares. Roles are defined by the product; they are assigned here.',
        name: 'Role',
        about: 'Description',
        carries: 'Carries',
        operatorOnly: 'Operator only',
        systemOwner: 'System owner',
        identityRole: 'Cratis Identity',
        operations: 'Operations',
        operation: 'Operation',
        kind: 'Kind',
        requires: 'Requires',
        anonymous: 'Anonymous',
        empty: 'The product declares no roles.',
        noOperations: 'The product declares no operations.'
    },
    systems: {
        title: 'Systems',
        description: 'Roles of machine callers. Leave the client id empty to give the role to every machine caller.',
        client: 'Client id',
        everyCaller: 'Every machine caller',
        empty: 'No machine caller holds a role.'
    },
    history: {
        title: 'History',
        when: 'When',
        who: 'Who',
        what: 'What',
        about: 'About',
        empty: 'Nothing has been decided in this tenant yet.'
    },
    undeclared: {
        title: 'Undeclared',
        description: 'Roles that are assigned but that the product does not declare. They are kept but never effective.',
        holder: 'Held by',
        empty: 'Every assigned role is declared.'
    },
    notConnected: {
        title: 'Not connected',
        message: 'This product has not reported the roles it declares yet. Roles can be assigned once it does.'
    }
};

/**
 * The texts of the access control pages.
 */
export type AccessControlLabels = typeof labels;
