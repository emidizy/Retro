import { Config } from '@stencil/core';

export const config: Config = {
  namespace: 'retro',
  sourceMap: true,
  globalStyle: 'src/global/app.css',
  outputTargets: [
    {
      type: 'www',
      dir: '../Retro.Backend/Retro.WebApi/wwwroot',
      serviceWorker: null
    }
  ],
  devServer: {
    port: 3333,
    historyApiFallback: {
      index: '/index.html'
    }
  }
};
