// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { OwnerOf, SetProductOwner } from '@cratis/identity.access-control/Ownership';
import { useState } from 'react';
import { AccessControlProps, productOf } from '../AccessControlProps.js';
import { stateOf } from '../status.js';
import { OwnershipView } from './OwnershipView.js';

/**
 * Which tenant owns the product, and whether its people may enter every tenant. Only the operator sees and changes it.
 */
export const OwnershipPage = ({ product }: AccessControlProps) => {
    const id = productOf(product);
    const [owner, refresh] = OwnerOf.use({ product: id });
    const [set] = SetProductOwner.use();
    const [isBusy, setIsBusy] = useState(false);

    const save = async (ownerTenant: string, mayEnterAnyTenant: boolean) => {
        setIsBusy(true);
        try {
            set.product = id;
            set.ownerTenant = ownerTenant;
            set.ownerMembersMayEnterAnyTenant = mayEnterAnyTenant;
            if ((await set.execute()).isSuccess) {
                await refresh();
            }
        } finally {
            setIsBusy(false);
        }
    };

    return (
        <OwnershipView
            ownership={owner.isSuccess ? { ownerTenant: owner.data.ownerTenant ?? '', mayEnterAnyTenant: owner.data.ownerMembersMayEnterAnyTenant, isDecided: owner.data.isDecided } : { ownerTenant: '', mayEnterAnyTenant: false, isDecided: false }}
            isBusy={isBusy}
            {...stateOf(owner)}
            onSave={(ownerTenant, mayEnterAnyTenant) => void save(ownerTenant, mayEnterAnyTenant)} />
    );
};
