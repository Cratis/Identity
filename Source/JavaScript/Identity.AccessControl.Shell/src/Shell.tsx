// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Arc } from '@cratis/arc.react';
import { CratisComponentsProvider } from '@cratis/components';
import { Button } from '@cratis/components/Common';
import { KnownTenants } from '@cratis/identity.access-control/Tenancy';
import { AccessControlPages } from '@cratis/identity.access-control.react';
import { useEffect, useState } from 'react';
import logo from './cratis-logo.svg';

/**
 * A product the host controls access for, as /access/products.json lists it.
 */
interface ShellProduct {
    /** The name the host configured. */
    name: string;

    /** The product identifier. */
    product: string;
}

const Tenants = ({ product, tenant, onChange }: { product: string; tenant: string; onChange: (tenant: string) => void }) => {
    const [tenants] = KnownTenants.use({ product: product as never });
    const known = tenants.isSuccess ? tenants.data.map(known => known.tenant) : [];
    useEffect(() => {
        if (tenant.length === 0 && known.length > 0) {
            onChange(known[0]);
        }
    }, [known, tenant, onChange]);

    return (
        <label className='shell__tenant'>
            <span>Tenant</span>
            <select className='access-control-select' value={tenant} onChange={event => onChange(event.target.value)}>
                {known.map(name => <option key={name} value={name}>{name}</option>)}
            </select>
        </label>
    );
};

/**
 * The Cratis-branded shell of the access control pages: products in the left navigation, light and dark.
 */
export const Shell = () => {
    const [products, setProducts] = useState<ShellProduct[]>([]);
    const [current, setCurrent] = useState<ShellProduct | undefined>();
    const [tenant, setTenant] = useState('');
    const [dark, setDark] = useState(() => window.matchMedia?.('(prefers-color-scheme: dark)').matches ?? false);

    useEffect(() => {
        void fetch('/access/products.json', { credentials: 'same-origin' })
            .then(response => response.ok ? response.json() as Promise<ShellProduct[]> : [])
            .then(listed => {
                setProducts(listed);
                setCurrent(listed[0]);
            });
    }, []);

    useEffect(() => {
        document.documentElement.classList.toggle('dark', dark);
        document.documentElement.dataset.theme = dark ? 'dark' : 'light';
    }, [dark]);

    return (
        <Arc>
            <CratisComponentsProvider>
                <div className='shell'>
                    <nav className='shell__navigation' aria-label='Products'>
                        <div className='shell__brand'>
                            <img src={logo} alt='Cratis' />
                            <span>Access control</span>
                        </div>
                        <ul className='shell__products'>
                            {products.map(product => (
                                <li key={product.product}>
                                    <button
                                        type='button'
                                        className='shell__product'
                                        aria-current={product.product === current?.product ? 'page' : undefined}
                                        onClick={() => { setCurrent(product); setTenant(''); }}>
                                        {product.name}
                                    </button>
                                </li>
                            ))}
                        </ul>
                        <div className='shell__footer'>
                            <Button variant='ghost' size='small' label={dark ? 'Light' : 'Dark'} onClick={() => setDark(!dark)} />
                        </div>
                    </nav>
                    <main className='shell__main'>
                        {current && <Tenants product={current.product} tenant={tenant} onChange={setTenant} />}
                        {current && tenant.length > 0 && <AccessControlPages key={`${current.product}/${tenant}`} product={current.product} tenant={tenant} />}
                    </main>
                </div>
            </CratisComponentsProvider>
        </Arc>
    );
};
