// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { UndeclaredAssignments } from '@cratis/identity.access-control/Declarations';
import { describeMember } from '../MemberInput.js';
import { AccessControlProps, productOf } from '../AccessControlProps.js';
import { labels } from '../labels.js';
import { stateOf } from '../status.js';
import { UndeclaredView } from './UndeclaredView.js';

/**
 * The roles that are assigned for a product but that it does not declare.
 */
export const UndeclaredPage = ({ product }: AccessControlProps) => {
    const [assignments] = UndeclaredAssignments.use({ product: productOf(product) });

    return (
        <UndeclaredView
            assignments={assignments.isSuccess ? assignments.data.map(assignment => ({
                tenant: assignment.tenant,
                holder: assignment.member
                    ? `${describeMember(assignment.member)} · ${assignment.tenant}`
                    : assignment.group
                        ? `${assignment.group.toString()} · ${assignment.tenant}`
                        : assignment.client || labels.systems.everyCaller,
                role: assignment.role
            })) : []}
            {...stateOf(assignments)} />
    );
};
