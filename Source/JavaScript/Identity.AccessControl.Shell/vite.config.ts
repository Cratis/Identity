// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineConfig } from 'vite';

// Built into the Identity host's wwwroot, which serves it at /access/.
export default defineConfig({
    base: '/access/',
    build: {
        outDir: '../../Identity.Host/wwwroot/access',
        emptyOutDir: true,
        // One bundle for the whole shell: it is served once and cached.
        chunkSizeWarningLimit: 1500
    }
});
