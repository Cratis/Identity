// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { labels } from './labels.js';

/**
 * Says that the product has not reported the roles it declares yet.
 */
export const NotConnected = () => (
    <section className='access-control-not-connected' aria-labelledby='access-control-not-connected-title'>
        <h2 id='access-control-not-connected-title' className='access-control-page__title'>{labels.notConnected.title}</h2>
        <p>{labels.notConnected.message}</p>
    </section>
);
