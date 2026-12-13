// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { AccessHistory, AccessHistoryEntry } from '@cratis/identity.access-control/History';
import { describeMember } from '../MemberInput.js';
import { AccessControlProps, productOf } from '../AccessControlProps.js';
import { stateOf } from '../status.js';
import { HistoryView } from './HistoryView.js';

const aboutOf = (entry: AccessHistoryEntry) =>
    [entry.member ? describeMember(entry.member) : undefined, entry.groupName ?? entry.group?.toString(), entry.role]
        .filter(part => part !== undefined && part !== null && `${part}`.length > 0)
        .join(' · ');

/**
 * What has been decided about access in a tenant, newest first.
 */
export const HistoryPage = ({ product, tenant }: AccessControlProps) => {
    const [history] = AccessHistory.use({ product: productOf(product), tenant });

    return (
        <HistoryView
            entries={history.isSuccess ? history.data.map(entry => ({
                decidedAt: entry.decidedAt,
                decidedBy: entry.decidedBy.onBehalfOf ? `${entry.decidedBy.name} (for ${entry.decidedBy.onBehalfOf})` : entry.decidedBy.name,
                decision: entry.decision,
                about: aboutOf(entry)
            })) : []}
            {...stateOf(history)} />
    );
};
